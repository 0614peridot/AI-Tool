"""ComfyUI 서버와 통신하여 이미지를 생성하는 도우미 모듈입니다."""

from __future__ import annotations

import json
import time
import uuid
from pathlib import Path
from typing import Any
from urllib import error, parse, request


class ComfyUIHelper:
    """ComfyUI 워크플로우를 실행하고 결과 이미지를 저장하는 헬퍼 클래스입니다."""

    def __init__(
        self,
        server_url: str = "http://127.0.0.1:8188",
        workflow_path: str | Path | None = None,
        output_dir: str | Path | None = None,
        timeout_seconds: int = 180,
        poll_interval_seconds: float = 1.0,
    ) -> None:
        """ComfyUI 연결 정보와 기본 경로를 초기화합니다."""
        base_dir = Path(__file__).resolve().parents[2]

        self.server_url = server_url.rstrip("/")
        self.workflow_path = self._resolve_workflow_path(base_dir, workflow_path)
        self.output_dir = self._resolve_output_dir(base_dir, output_dir)
        self.timeout_seconds = timeout_seconds
        self.poll_interval_seconds = poll_interval_seconds
        self.client_id = str(uuid.uuid4())

    def generate_image(
        self,
        workflow: dict[str, Any] | None = None,
        timeout_seconds: int | None = None,
    ) -> list[str]:
        """워크플로우를 ComfyUI에 전송하고 완료된 결과 이미지를 저장한 뒤 경로 목록을 반환합니다."""
        workflow_data = workflow if workflow is not None else self._load_workflow()
        prompt_id = self._queue_prompt(workflow_data)
        history = self._wait_for_completion(
            prompt_id=prompt_id,
            timeout_seconds=timeout_seconds or self.timeout_seconds,
        )
        image_infos = self._collect_image_infos(history, prompt_id)

        if not image_infos:
            raise RuntimeError("ComfyUI 실행은 완료되었지만 결과 이미지 정보를 찾지 못했습니다.")

        self._ensure_output_dir()

        saved_paths: list[str] = []
        for index, image_info in enumerate(image_infos, start=1):
            saved_paths.append(str(self._download_image(image_info, prompt_id, index)))

        return saved_paths

    def _resolve_workflow_path(
        self,
        base_dir: Path,
        workflow_path: str | Path | None,
    ) -> Path:
        """湲곕낯 ?뚰겕?뚮줈??寃쎈줈瑜?쁽 ?꾩젣 援ъ“?먯꽌 ?덉쟾?섍쾶 寃곗젙?⑸땲??"""
        if workflow_path is not None:
            candidate = Path(workflow_path)
            if not candidate.is_absolute():
                candidate = base_dir / candidate
            return candidate.resolve()

        default_candidates = [
            base_dir / "Server" / "texture_basic.json",
            base_dir / "Server" / "workflows" / "texture_basic.json",
        ]
        for candidate in default_candidates:
            if candidate.is_file():
                return candidate

        return default_candidates[0]

    def _resolve_output_dir(
        self,
        base_dir: Path,
        output_dir: str | Path | None,
    ) -> Path:
        """湲곕낯 異쒕젰 ?붾뜑瑜?쁽 ?꾩젣 湲곗?으濡?일관되寃?寃곗젙?⑸땲??"""
        if output_dir is None:
            return base_dir / "Assets" / "output"

        candidate = Path(output_dir)
        if not candidate.is_absolute():
            candidate = base_dir / candidate
        return candidate.resolve()

    def _ensure_output_dir(self) -> None:
        """寃곌낵 ?대?吏瑜???λ븷 異쒕젰 ?붾뜑媛 ?ㅼ긽 議댁옱?섎룄濡?蹂댁옣?⑸땲??"""
        self.output_dir.mkdir(parents=True, exist_ok=True)

    def _load_workflow(self) -> dict[str, Any]:
        """기본 워크플로우 JSON 파일을 읽어 사전 형태로 반환합니다."""
        if not self.workflow_path.is_file():
            raise FileNotFoundError(
                f"워크플로우 파일을 찾을 수 없습니다: {self.workflow_path}"
            )

        try:
            with self.workflow_path.open("r", encoding="utf-8") as file:
                workflow_data = json.load(file)
        except json.JSONDecodeError as exc:
            raise RuntimeError("워크플로우 JSON 형식이 올바르지 않습니다.") from exc

        if not isinstance(workflow_data, dict) or not workflow_data:
            raise RuntimeError("워크플로우 데이터가 비어 있거나 형식이 올바르지 않습니다.")

        return workflow_data

    def _queue_prompt(self, workflow: dict[str, Any]) -> str:
        """ComfyUI의 프롬프트 큐에 워크플로우를 등록하고 프롬프트 ID를 반환합니다."""
        payload = {
            "prompt": workflow,
            "client_id": self.client_id,
        }
        response_data = self._request_json(
            path="/prompt",
            method="POST",
            payload=payload,
        )

        prompt_id = response_data.get("prompt_id")
        if not isinstance(prompt_id, str) or not prompt_id.strip():
            raise RuntimeError("ComfyUI 응답에서 prompt_id를 찾지 못했습니다.")

        return prompt_id

    def _wait_for_completion(
        self,
        prompt_id: str,
        timeout_seconds: int,
    ) -> dict[str, Any]:
        """ComfyUI 히스토리를 주기적으로 조회하여 작업 완료 여부를 확인합니다."""
        started_at = time.monotonic()

        while time.monotonic() - started_at < timeout_seconds:
            history_response = self._request_json(
                path=f"/history/{parse.quote(prompt_id)}",
                method="GET",
            )

            if not isinstance(history_response, dict):
                raise RuntimeError("ComfyUI 히스토리 응답 형식이 올바르지 않습니다.")

            prompt_history = history_response.get(prompt_id)
            if isinstance(prompt_history, dict):
                status = prompt_history.get("status")
                if isinstance(status, dict):
                    completed = status.get("completed")
                    if completed is True:
                        return prompt_history

                    # 실행은 끝났지만 실패한 경우를 조기에 감지합니다.
                    status_str = status.get("status_str")
                    if status_str == "error":
                        messages = status.get("messages")
                        raise RuntimeError(
                            f"ComfyUI 작업이 실패했습니다: {messages if messages else '상세 메시지 없음'}"
                        )

            time.sleep(self.poll_interval_seconds)

        raise TimeoutError(
            f"ComfyUI 이미지 생성이 {timeout_seconds}초 안에 완료되지 않았습니다."
        )

    def _collect_image_infos(
        self,
        history: dict[str, Any],
        prompt_id: str,
    ) -> list[dict[str, str]]:
        """히스토리 데이터에서 결과 이미지 다운로드에 필요한 정보를 수집합니다."""
        outputs = history.get("outputs")
        if not isinstance(outputs, dict):
            return []

        image_infos: list[dict[str, str]] = []
        for node_output in outputs.values():
            if not isinstance(node_output, dict):
                continue

            images = node_output.get("images")
            if not isinstance(images, list):
                continue

            for image in images:
                if not isinstance(image, dict):
                    continue

                filename = image.get("filename")
                subfolder = image.get("subfolder", "")
                folder_type = image.get("type", "output")

                if not isinstance(filename, str) or not filename.strip():
                    continue
                if not isinstance(subfolder, str):
                    subfolder = ""
                if not isinstance(folder_type, str) or not folder_type.strip():
                    folder_type = "output"

                image_infos.append(
                    {
                        "filename": filename,
                        "subfolder": subfolder,
                        "type": folder_type,
                    }
                )

        # 같은 파일명이 여러 번 보일 수 있어 프롬프트 ID 기준 이름으로 저장만 하고 여기서는 중복 제거하지 않습니다.
        return image_infos

    def _download_image(
        self,
        image_info: dict[str, str],
        prompt_id: str,
        index: int,
    ) -> Path:
        """ComfyUI 결과 이미지를 다운로드하여 출력 폴더에 저장합니다."""
        query = parse.urlencode(image_info)
        image_url = f"{self.server_url}/view?{query}"

        try:
            with request.urlopen(image_url) as response:
                image_bytes = response.read()
                content_type = response.headers.get("Content-Type", "")
        except error.HTTPError as exc:
            detail = exc.read().decode("utf-8", errors="ignore")
            raise RuntimeError(f"결과 이미지 다운로드에 실패했습니다: {detail}") from exc
        except error.URLError as exc:
            raise RuntimeError(f"ComfyUI 결과 이미지 서버 연결에 실패했습니다: {exc.reason}") from exc

        extension = self._resolve_extension(
            filename=image_info["filename"],
            content_type=content_type,
        )
        self._ensure_output_dir()
        save_path = self.output_dir / f"{prompt_id}_{index}{extension}"
        save_path.write_bytes(image_bytes)
        return save_path

    def _resolve_extension(self, filename: str, content_type: str) -> str:
        """다운로드한 이미지의 저장 확장자를 안전하게 결정합니다."""
        suffix = Path(filename).suffix
        if suffix:
            return suffix

        normalized_type = content_type.lower()
        if "png" in normalized_type:
            return ".png"
        if "jpeg" in normalized_type or "jpg" in normalized_type:
            return ".jpg"
        if "webp" in normalized_type:
            return ".webp"

        return ".bin"

    def _request_json(
        self,
        path: str,
        method: str,
        payload: dict[str, Any] | None = None,
    ) -> dict[str, Any]:
        """ComfyUI HTTP API를 호출하고 JSON 응답을 반환합니다."""
        request_data = None
        headers: dict[str, str] = {}

        if payload is not None:
            request_data = json.dumps(payload).encode("utf-8")
            headers["Content-Type"] = "application/json"

        req = request.Request(
            url=f"{self.server_url}{path}",
            data=request_data,
            headers=headers,
            method=method,
        )

        try:
            with request.urlopen(req) as response:
                raw_data = response.read().decode("utf-8")
        except error.HTTPError as exc:
            detail = exc.read().decode("utf-8", errors="ignore")
            raise RuntimeError(f"ComfyUI 요청이 실패했습니다: {detail}") from exc
        except error.URLError as exc:
            raise RuntimeError(f"ComfyUI 서버 연결에 실패했습니다: {exc.reason}") from exc

        try:
            response_data = json.loads(raw_data)
        except json.JSONDecodeError as exc:
            raise RuntimeError("ComfyUI 응답을 JSON으로 해석하지 못했습니다.") from exc

        if not isinstance(response_data, dict):
            raise RuntimeError("ComfyUI 응답 형식이 예상과 다릅니다.")

        return response_data
