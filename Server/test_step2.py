"""STEP 2 테스트: WorkflowManager + ComfyUIHelper."""

from __future__ import annotations

from pathlib import Path

from modules.comfyui_helper import ComfyUIHelper
from modules.workflow_manager import WorkfowManager


TEST_NAME = "STEP 2 테스트: WorkflowManager + ComfyUIHelper"
SERVER_URL = "http://127.0.0.1:8188"
OUTPUT_DIR = Path(__file__).resolve().parents[1] / "Assets" / "output"
PREFERRED_WORKFLOW_DIR = Path(__file__).resolve().with_name("workflows")
LEGACY_WORKFLOW_FILE = Path(__file__).resolve().with_name("texture_basic.json")
WORKFLOW_FILE_NAME = "texture_basic.json"


def _resolve_workflow_file() -> Path:
    """요구사항의 workflows 경로를 우선 사용하고, 현재 저장소 구조도 함께 지원합니다."""
    preferred_file = PREFERRED_WORKFLOW_DIR / WORKFLOW_FILE_NAME
    if preferred_file.is_file():
        return preferred_file

    if LEGACY_WORKFLOW_FILE.is_file():
        return LEGACY_WORKFLOW_FILE

    raise FileNotFoundError(
        f"워크플로우 파일을 찾을 수 없습니다: {preferred_file}"
    )


def run_step2_test() -> bool:
    """WorkflowManager로 워크플로우를 만들고 ComfyUIHelper로 이미지를 생성합니다."""
    workflow_file = _resolve_workflow_file()

    manager = WorkfowManager(template_dir=workflow_file.parent)
    workflow = manager.get_workflow(
        template_name=workflow_file.stem,
        positive_prompt="A cute dog on white bg",
        negative_prompt="",
        seed=42,
        width=512,
        height=512,
    )

    helper = ComfyUIHelper(
        server_url=SERVER_URL,
        workflow_path=workflow_file,
        output_dir=OUTPUT_DIR,
        timeout_seconds=180,
        poll_interval_seconds=1.0,
    )
    saved_paths = helper.generate_image(workflow=workflow)

    return bool(saved_paths)


if __name__ == "__main__":
    print(f"테스트명: {TEST_NAME}")

    success = False
    try:
        success = run_step2_test()
    except Exception as exc:
        print(f"오류: {exc}")

    print(f"이미지 생성 성공 여부: {success}")
