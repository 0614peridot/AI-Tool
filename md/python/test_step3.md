# 요구사항
`test_step3.py`를 만들고 AITestGenerator 를 사용한 테스트 코드 작성.

- AITextureGenerator 클래스의 코드는 참조만 하고 절대 변경하지 말 것.
- 환경변수(.env) : OPENAI_API_KEY
- AITextureGenerator 구동:
    - 요청: "우주 정거장 바닥 금속 타일 텍스쳐"
    - width: 1024, height: 1024
    - use_llm: llm 사용 여부 파라미터로 전달\
- 테스트명: "STEP 3 테스트: AITextureGenerator"