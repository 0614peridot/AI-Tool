"""STEP 1 테스트: ComfyUIHelper."""

from __future__ import annotations

import tempfile
import unittest
from pathlib import Path

from modules.comfyui_helper import ComfyUIHelper


TEST_NAME = "STEP 1 테스트: ComfyUIHelper"
SERVER_URL = "http://127.0.0.1:8188"
WORKFLOW_PATH = Path(__file__).with_name("texture_basic.json")


class TestComfyUIHelper(unittest.TestCase):
    """ComfyUIHelper.generate_image 동작을 실제 ComfyUI 서버로 검증한다."""

    def test_generate_image(self) -> None:
        """STEP 1 테스트: ComfyUIHelper"""
        self.assertTrue(
            WORKFLOW_PATH.is_file(),
            f"워크플로 파일을 찾을 수 없습니다: {WORKFLOW_PATH}",
        )

        with tempfile.TemporaryDirectory(prefix="comfyui_step1_") as temp_dir:
            helper = ComfyUIHelper(
                server_url=SERVER_URL,
                workflow_path=WORKFLOW_PATH,
                output_dir=temp_dir,
                timeout_seconds=180,
                poll_interval_seconds=1.0,
            )

            saved_paths = helper.generate_image()

            self.assertIsInstance(saved_paths, list)
            self.assertGreater(len(saved_paths), 0, "생성된 이미지 경로가 없습니다.")

            for saved_path in saved_paths:
                image_path = Path(saved_path)
                self.assertTrue(image_path.is_file(), f"이미지 파일이 없습니다: {saved_path}")
                self.assertGreater(
                    image_path.stat().st_size,
                    0,
                    f"이미지 파일이 비어 있습니다: {saved_path}",
                )


if __name__ == "__main__":
    print(TEST_NAME)
    unittest.main(verbosity=2)
