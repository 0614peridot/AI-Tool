"""ComfyUI 워크플로우 템플릿을 읽고 동적 값을 반영하는 관리 모듈입니다."""

from __future__ import annotations

import copy
import json
from pathlib import Path
from typing import Any


class WorkfowManager:
    """워크플로우 템플릿을 불러와 프롬프트와 생성 옵션을 반영하는 관리자입니다."""

    def __init__(self, template_dir: str | Path | None = None) -> None:
        """워크플로우 템플릿이 저장된 기본 디렉터리를 초기화합니다."""
        base_dir = Path(__file__).resolve().parents[2]
        self.template_dir = (
            Path(template_dir)
            if template_dir is not None
            else base_dir / "Server"
        )

    def get_workflow(
        self,
        template_name: str,
        positive_prompt: str,
        negative_prompt: str,
        seed: int,
        width: int,
        height: int,
    ) -> dict[str, Any]:
        """템플릿 이름과 프롬프트, 시드, 이미지 크기를 반영한 워크플로우를 반환합니다."""
        workflow = self._load_template(template_name)
        workflow = copy.deepcopy(workflow)

        sampler_node = self._find_sampler_node(workflow)
        sampler_inputs = sampler_node["inputs"]

        sampler_inputs["seed"] = seed

        # KSampler가 참조하는 텍스트 인코더 노드를 찾아 프롬프트를 교체합니다.
        positive_node_id = self._extract_node_id(sampler_inputs.get("positive"), "긍정 프롬프트")
        negative_node_id = self._extract_node_id(sampler_inputs.get("negative"), "부정 프롬프트")

        self._update_text_node(workflow, positive_node_id, positive_prompt, "긍정 프롬프트")
        self._update_text_node(workflow, negative_node_id, negative_prompt, "부정 프롬프트")

        # KSampler가 참조하는 latent 노드를 찾아 이미지 크기를 교체합니다.
        latent_node_id = self._extract_node_id(sampler_inputs.get("latent_image"), "이미지 크기")
        self._update_size_node(workflow, latent_node_id, width, height)

        return workflow

    def _load_template(self, template_name: str) -> dict[str, Any]:
        """템플릿 이름에 해당하는 JSON 파일을 읽어 워크플로우 사전으로 반환합니다."""
        if not template_name or not template_name.strip():
            raise ValueError("템플릿 이름은 비어 있을 수 없습니다.")

        normalized_name = (
            template_name
            if template_name.lower().endswith(".json")
            else f"{template_name}.json"
        )
        template_path = self.template_dir / normalized_name

        if not template_path.is_file():
            raise FileNotFoundError(f"워크플로우 템플릿을 찾을 수 없습니다: {template_path}")

        try:
            with template_path.open("r", encoding="utf-8") as file:
                workflow = json.load(file)
        except json.JSONDecodeError as exc:
            raise RuntimeError(f"워크플로우 템플릿 JSON 형식이 올바르지 않습니다: {template_path}") from exc

        if not isinstance(workflow, dict) or not workflow:
            raise RuntimeError(f"워크플로우 템플릿 내용이 비어 있거나 형식이 올바르지 않습니다: {template_path}")

        return workflow

    def _find_sampler_node(self, workflow: dict[str, Any]) -> dict[str, Any]:
        """워크플로우에서 프롬프트와 시드를 제어하는 KSampler 노드를 찾습니다."""
        for node in workflow.values():
            if not isinstance(node, dict):
                continue

            if node.get("class_type") != "KSampler":
                continue

            inputs = node.get("inputs")
            if isinstance(inputs, dict):
                return node

        raise RuntimeError("워크플로우에서 KSampler 노드를 찾을 수 없습니다.")

    def _extract_node_id(self, reference: Any, field_name: str) -> str:
        """노드 참조 값에서 실제 노드 ID를 추출합니다."""
        if (
            isinstance(reference, list)
            and reference
            and isinstance(reference[0], str)
            and reference[0].strip()
        ):
            return reference[0]

        raise RuntimeError(f"워크플로우에서 {field_name} 참조 노드를 찾을 수 없습니다.")

    def _update_text_node(
        self,
        workflow: dict[str, Any],
        node_id: str,
        text: str,
        field_name: str,
    ) -> None:
        """지정한 텍스트 인코더 노드의 프롬프트 문자열을 교체합니다."""
        node = workflow.get(node_id)
        if not isinstance(node, dict):
            raise RuntimeError(f"워크플로우에서 {field_name} 노드를 찾을 수 없습니다: {node_id}")

        inputs = node.get("inputs")
        if not isinstance(inputs, dict):
            raise RuntimeError(f"워크플로우의 {field_name} 노드 입력 형식이 올바르지 않습니다: {node_id}")

        inputs["text"] = text

    def _update_size_node(
        self,
        workflow: dict[str, Any],
        node_id: str,
        width: int,
        height: int,
    ) -> None:
        """지정한 latent 이미지 노드의 너비와 높이를 교체합니다."""
        if width <= 0 or height <= 0:
            raise ValueError("이미지 크기는 0보다 큰 정수여야 합니다.")

        node = workflow.get(node_id)
        if not isinstance(node, dict):
            raise RuntimeError(f"워크플로우에서 이미지 크기 노드를 찾을 수 없습니다: {node_id}")

        inputs = node.get("inputs")
        if not isinstance(inputs, dict):
            raise RuntimeError(f"워크플로우의 이미지 크기 노드 입력 형식이 올바르지 않습니다: {node_id}")

        inputs["width"] = width
        inputs["height"] = height
