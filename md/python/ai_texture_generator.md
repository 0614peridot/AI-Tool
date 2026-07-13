# 역할
당신읜 phthon AI 파이프라인 설계 전문가입니다.

# 배경
`Server/modules`에 다음 모듈이 구현되어 있습니다.
- llm_helper.py: LLMHelper 클래스
- comfyui_helper.py: ComfyUIHelper 클래스
- workflow_manager.py: WorkflowManager 클래스

# 요구사항
- `Server/modules/ai_texture_generator.py`를 만들고 AITextureGenerator 클래스 작성
- generate_texture(prompt, width, height, template, use_llm) 매서드
    - use_llm=True 면 LLMHelper로 자연어를 Stable diffusion 프롬프트(positive)로 변환
    - WorkflowManager 로 워크플로우 조립
    - ComfyUIHelper로 이미지를 생성
    - 이미지는 `Assets/output/` 경로에 `T_AI_` 접두사로 저장
    - dict 형태로 결과 반환: {success, image_path, error}
    - PROMPT_OPTIMIZER_SYSTEM 상수에 Few-shot 예시 포함한 시스템 프롬프트 작성
    - 클래스 및 함수에는 설명 주석을 달고, 문구는 반드시 한글로 작성해 주세요.