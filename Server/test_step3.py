"""STEP 3 테스트: AITextureGenerator."""

from __future__ import annotations

import os
import sys
from pathlib import Path

from modules.ai_texture_generator import AITextureGenerator
from modules.workflow_manager import WorkfowManager


TEST_NAME = "STEP 3 테스트: AITextureGenerator"
DEFAULT_PROMPT = "우주 정거장 바닥 금속 타일 텍스쳐"
DEFAULT_WIDTH = 1024
DEFAULT_HEIGHT = 1024
DEFAULT_TEMPLATE = "texture_basic"
WORKFLOW_DIR = Path(__file__).resolve().with_name("workflows")


def _load_env_file() -> None:
    """프로젝트 루트의 .env 파일을 읽어 필요한 환경변수를 현재 프로세스에 반영합니다."""
    env_path = Path(__file__).resolve().parents[1] / ".env"
    if not env_path.is_file():
        return

    for line in env_path.read_text(encoding="utf-8").splitlines():
        stripped = line.strip()
        if not stripped or stripped.startswith("#") or "=" not in stripped:
            continue

        key, value = stripped.split("=", 1)
        key = key.strip()
        value = value.strip().strip('"').strip("'")
        if key and key not in os.environ:
            os.environ[key] = value


def _parse_use_llm(argv: list[str]) -> bool:
    """명령줄 인수에서 LLM 사용 여부를 읽고 기본값은 True로 반환합니다."""
    if len(argv) < 2:
        return True

    value = argv[1].strip().lower()
    if value in {"true", "1", "yes", "y", "on"}:
        return True
    if value in {"false", "0", "no", "n", "off"}:
        return False

    raise ValueError("use_llm 인수는 true 또는 false 형태로 입력해야 합니다.")


def run_step3_test(use_llm: bool) -> dict[str, str | bool | None]:
    """AITextureGenerator를 사용해 텍스처 생성을 실행하고 결과 사전을 반환합니다."""
    _load_env_file()

    generator = AITextureGenerator(
        workflow_manager=WorkfowManager(template_dir=WORKFLOW_DIR)
    )
    return generator.generate_texture(
        prompt=DEFAULT_PROMPT,
        width=DEFAULT_WIDTH,
        height=DEFAULT_HEIGHT,
        template=DEFAULT_TEMPLATE,
        use_llm=use_llm,
    )


if __name__ == "__main__":
    print(f"테스트명: {TEST_NAME}")

    success = False
    try:
        result = run_step3_test(use_llm=_parse_use_llm(sys.argv))
        success = bool(result.get("success"))

        image_path = result.get("image_path")
        error = result.get("error")

        if image_path:
            print(f"생성된 이미지 경로: {image_path}")
        if error:
            print(f"오류: {error}")
    except Exception as exc:
        print(f"오류: {exc}")

    print(f"이미지 생성 성공 여부: {success}")
