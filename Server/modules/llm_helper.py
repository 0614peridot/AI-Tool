"""OpenAI REST API를 사용하기 위한 LLM 도우미 모듈입니다."""

from __future__ import annotations

import json
import os
from typing import Any
from urllib import error, request


class LLMhelper:
    """OpenAI API를 호출하고 어시스턴트 응답 텍스트를 반환하는 도우미 클래스입니다."""

    def __init__(self) -> None:
        """환경변수에서 API 키를 읽고 없으면 즉시 예외를 발생시킵니다."""
        self.api_key = os.getenv("OPENAI_API_KEY")
        if not self.api_key:
            raise ValueError("환경변수 OPENAI_API_KEY가 설정되어 있지 않습니다.")

        self.model = "gpt-4o-mini"
        self.max_output_tokens = 512
        self.api_url = "https://api.openai.com/v1/responses"

    def generate_text(self, prompt: str, instructions: str | None = None) -> str:
        """사용자 입력을 OpenAI API로 전송하고 어시스턴트의 텍스트만 반환합니다."""
        if not prompt or not prompt.strip():
            raise ValueError("프롬프트는 비어 있을 수 없습니다.")

        payload: dict[str, Any] = {
            "model": self.model,
            "input": prompt,
            "max_output_tokens": self.max_output_tokens,
        }

        if instructions:
            payload["instructions"] = instructions

        req = request.Request(
            self.api_url,
            data=json.dumps(payload).encode("utf-8"),
            headers={
                "Authorization": f"Bearer {self.api_key}",
                "Content-Type": "application/json",
            },
            method="POST",
        )

        try:
            with request.urlopen(req) as response:
                response_data = json.loads(response.read().decode("utf-8"))
        except error.HTTPError as exc:
            detail = exc.read().decode("utf-8", errors="ignore")
            raise RuntimeError(f"OpenAI API 요청에 실패했습니다: {detail}") from exc
        except error.URLError as exc:
            raise RuntimeError(f"OpenAI API 연결에 실패했습니다: {exc.reason}") from exc

        return self._extract_text(response_data)

    def _extract_text(self, response_data: dict[str, Any]) -> str:
        """응답 본문에서 어시스턴트가 생성한 텍스트만 추출합니다."""
        output_text = response_data.get("output_text")
        if isinstance(output_text, str) and output_text.strip():
            return output_text.strip()

        texts: list[str] = []
        for output_item in response_data.get("output", []):
            if output_item.get("role") != "assistant":
                continue

            for content_item in output_item.get("content", []):
                if content_item.get("type") == "output_text":
                    text_value = content_item.get("text", "")
                    if isinstance(text_value, str) and text_value.strip():
                        texts.append(text_value.strip())

        if texts:
            return "\n".join(texts)

        raise RuntimeError("OpenAI API 응답에서 어시스턴트 텍스트를 찾을 수 없습니다.")
