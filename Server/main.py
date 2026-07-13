"""Unity 클라이언트와 통신하는 FastAPI 서버 진입점."""

from __future__ import annotations

import os
import importlib
from pathlib import Path

from fastapi import FastAPI, HTTPException
from fastapi.middleware.cors import CORSMiddleware
from pydantic import BaseModel, Field

from ai_texture_generator import AITextureGenerator
from modules.workflow_manager import WorkfowManager


BASE_DIR = Path(__file__).resolve().parents[1]
WORKFLOW_DIR = Path(__file__).resolve().with_name("workflows")
DEFAULT_TEMPLATE = "texture_basic"


def load_env_file() -> None:
    """로컬 실행 시 사용할 수 있도록 프로젝트 루트의 .env를 읽습니다."""
    env_path = BASE_DIR / ".env"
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


# 로컬 환경 변수와 워크플로 경로를 먼저 준비한 뒤 생성기를 재사용합니다.
load_env_file()
texture_generator = AITextureGenerator(
    workflow_manager=WorkfowManager(template_dir=WORKFLOW_DIR)
)


class PingResponse(BaseModel):
    """서버 상태 확인 응답 모델."""

    status: str
    message: str


class TextureGenerationRequest(BaseModel):
    """Unity 클라이언트가 보내는 텍스쳐 생성 요청 모델."""

    prompt: str = Field(..., min_length=1, description="텍스쳐 생성에 사용할 프롬프트")
    width: int = Field(1024, gt=0, description="생성할 이미지 너비")
    height: int = Field(1024, gt=0, description="생성할 이미지 높이")
    template: str = Field(DEFAULT_TEMPLATE, min_length=1, description="워크플로 템플릿 이름")
    use_llm: bool = Field(True, description="프롬프트 최적화를 위한 LLM 사용 여부")


class TextureGenerationResponse(BaseModel):
    """텍스쳐 생성 결과 응답 모델."""

    success: bool
    image_path: str | None
    error: str | None
    message: str


class WorkflowListResponse(BaseModel):
    """사용 가능한 워크플로우 템플릿 목록 응답 모델."""

    success: bool
    workflows: list[str]
    error: str | None


app = FastAPI(
    title="Unity Texture Server",
    description="Unity 클라이언트와 AI 텍스쳐 생성을 연결하는 FastAPI 서버",
    version="1.0.0",
)

# Unity 클라이언트 테스트 편의를 위해 CORS를 전체 허용합니다.
app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)


@app.get("/ping", response_model=PingResponse)
def ping() -> PingResponse:
    """서버 상태를 확인하는 헬스 체크 엔드포인트입니다."""
    return PingResponse(
        status="ok",
        message="FastAPI 텍스쳐 서버가 정상 동작 중입니다.",
    )


def _generate_texture_impl(
    request: TextureGenerationRequest,
) -> TextureGenerationResponse:
    """AITextureGenerator를 이용해 텍스쳐를 생성하는 공통 처리 함수입니다."""
    result = texture_generator.generate_texture(
        prompt=request.prompt,
        width=request.width,
        height=request.height,
        template=request.template,
        use_llm=request.use_llm,
    )

    if not result["success"]:
        raise HTTPException(
            status_code=500,
            detail={
                "status": "error",
                "message": "텍스쳐 생성에 실패했습니다.",
                "error": result["error"],
            },
        )

    return TextureGenerationResponse(
        success=True,
        image_path=result["image_path"],
        error=None,
        message="텍스쳐 생성이 완료되었습니다.",
    )


@app.post("/api/texture/generate", response_model=TextureGenerationResponse)
def generate_texture_api(
    request: TextureGenerationRequest,
) -> TextureGenerationResponse:
    """Unity 클라이언트가 사용하는 텍스쳐 생성 엔드포인트입니다."""
    return _generate_texture_impl(request)


@app.post("/generate-texture", response_model=TextureGenerationResponse)
def generate_texture_legacy(
    request: TextureGenerationRequest,
) -> TextureGenerationResponse:
    """기존 테스트 호환을 위한 레거시 텍스쳐 생성 엔드포인트입니다."""
    return _generate_texture_impl(request)


@app.get("/api/texture/workflows", response_model=WorkflowListResponse)
def get_workflows() -> WorkflowListResponse:
    """사용 가능한 워크플로우 템플릿 목록을 반환합니다."""
    try:
        workflows = sorted(
            path.stem
            for path in WORKFLOW_DIR.glob("*.json")
            if path.is_file()
        )
        if not workflows:
            workflows = [DEFAULT_TEMPLATE]

        return WorkflowListResponse(
            success=True,
            workflows=workflows,
            error=None,
        )
    except Exception as exc:
        return WorkflowListResponse(
            success=False,
            workflows=[DEFAULT_TEMPLATE],
            error=str(exc),
        )


if __name__ == "__main__":
    # python Server/main.py 로 바로 실행할 수 있도록 로컬 실행 코드를 포함합니다.
    uvicorn_module = importlib.import_module("uvicorn")
    uvicorn_module.run(app, host="127.0.0.1", port=8000)
