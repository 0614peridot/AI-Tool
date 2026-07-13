"""AI 텍스처 생성 파이프라인을 구성하는 모듈입니다."""

from __future__ import annotations

import random
from datetime import datetime
from pathlib import Path

from .comfyui_helper import ComfyUIHelper
from .llm_helper import LLMhelper
from .workflow_manager import WorkfowManager


PROMPT_OPTIMIZER_SYSTEM = """
당신은 게임 에셋용 Stable Diffusion 프롬프트 최적화 전문가입니다.
입력된 한국어 또는 자연어 설명을 바탕으로 이미지 생성용 positive prompt만 영어로 작성하세요.

규칙:
1. 결과는 한 줄의 positive prompt만 출력합니다.
2. 설명, 제목, 따옴표, 번호, 마침표를 덧붙이지 않습니다.
3. 재질, 표면감, 반복 가능성, 조명, 디테일을 자연스럽게 보강합니다.
4. 텍스처 생성에 불필요한 문장형 표현은 피하고, 쉼표로 구분된 키워드 중심으로 작성합니다.
5. seamless, tileable 같은 표현은 자연스럽게 필요할 때 포함합니다.

예시 1
입력: 오래된 성벽에 쓰는 거친 회색 돌 텍스처
출력: rough gray stone wall texture, aged castle masonry, weathered surface, cracked stone blocks, subtle dirt, high detail, realistic material, seamless, tileable

예시 2
입력: 귀여운 판타지 숲 바닥용 잔디
출력: stylized fantasy grass ground texture, soft green grass, tiny flowers, lush surface, whimsical forest floor, rich detail, seamless, tileable, game asset

예시 3
입력: 미래적인 우주선 내부 금속 바닥
출력: futuristic spaceship metal floor texture, brushed metal panels, sci-fi surface, subtle scratches, industrial details, cool tones, high detail, seamless, tileable
""".strip()


class AITextureGenerator:
    """텍스처 생성에 필요한 LLM, 워크플로우, ComfyUI 호출을 묶어 주는 클래스입니다."""

    def __init__(
        self,
        llm_helper: LLMhelper | None = None,
        workflow_manager: WorkfowManager | None = None,
        comfyui_helper: ComfyUIHelper | None = None,
    ) -> None:
        """기본 의존성을 초기화하고 출력 경로를 준비합니다."""
        self.base_dir = Path(__file__).resolve().parents[2]
        self.output_dir = self.base_dir / "Assets" / "output"
        self.output_dir.mkdir(parents=True, exist_ok=True)

        self.llm_helper = llm_helper
        self.workflow_manager = workflow_manager or WorkfowManager()
        self.comfyui_helper = comfyui_helper or ComfyUIHelper(output_dir=self.output_dir)

    def generate_texture(
        self,
        prompt: str,
        width: int,
        height: int,
        template: str,
        use_llm: bool,
    ) -> dict[str, str | bool | None]:
        """입력 프롬프트로 텍스처를 생성하고 저장 결과를 사전 형태로 반환합니다."""
        try:
            self._validate_inputs(prompt=prompt, width=width, height=height, template=template)

            positive_prompt = self._build_positive_prompt(prompt=prompt, use_llm=use_llm)
            workflow = self.workflow_manager.get_workflow(
                template_name=template,
                positive_prompt=positive_prompt,
                negative_prompt="low quality, blurry, distorted, text, watermark, logo, artifacts",
                seed=random.randint(1, 2_147_483_647),
                width=width,
                height=height,
            )

            saved_paths = self.comfyui_helper.generate_image(workflow=workflow)
            if not saved_paths:
                raise RuntimeError("생성된 이미지 경로를 찾지 못했습니다.")

            renamed_paths = self._rename_output_files(saved_paths)

            return {
                "success": True,
                "image_path": renamed_paths[0],
                "error": None,
            }
        except Exception as exc:
            return {
                "success": False,
                "image_path": None,
                "error": str(exc),
            }

    def _validate_inputs(self, prompt: str, width: int, height: int, template: str) -> None:
        """텍스처 생성 전에 필수 입력값을 검사합니다."""
        if not prompt or not prompt.strip():
            raise ValueError("프롬프트는 비어 있을 수 없습니다.")
        if width <= 0 or height <= 0:
            raise ValueError("이미지 크기는 0보다 커야 합니다.")
        if not template or not template.strip():
            raise ValueError("워크플로우 템플릿 이름은 비어 있을 수 없습니다.")

    def _build_positive_prompt(self, prompt: str, use_llm: bool) -> str:
        """LLM 사용 여부에 따라 최종 positive prompt를 생성합니다."""
        if not use_llm:
            return prompt.strip()

        llm_helper = self.llm_helper or LLMhelper()
        optimized_prompt = llm_helper.generate_text(
            prompt=prompt.strip(),
            instructions=PROMPT_OPTIMIZER_SYSTEM,
        )
        return self._normalize_prompt_text(optimized_prompt)

    def _normalize_prompt_text(self, prompt_text: str) -> str:
        """LLM 응답에서 불필요한 줄바꿈과 인용부호를 정리합니다."""
        normalized = " ".join(line.strip() for line in prompt_text.splitlines() if line.strip())
        return normalized.strip().strip('"').strip("'")

    def _rename_output_files(self, saved_paths: list[str]) -> list[str]:
        """생성된 파일명을 프로젝트 규칙에 맞는 T_AI_ 접두사 형식으로 변경합니다."""
        timestamp = datetime.now().strftime("%Y%m%d_%H%M%S")
        renamed_paths: list[str] = []

        for index, saved_path in enumerate(saved_paths, start=1):
            source_path = Path(saved_path)
            extension = source_path.suffix or ".png"
            target_path = self.output_dir / f"T_AI_{timestamp}_{index}{extension}"

            if source_path.resolve() == target_path.resolve():
                renamed_paths.append(str(target_path))
                continue

            counter = 1
            while target_path.exists():
                target_path = self.output_dir / f"T_AI_{timestamp}_{index}_{counter}{extension}"
                counter += 1

            source_path.replace(target_path)
            renamed_paths.append(str(target_path))

        return renamed_paths
