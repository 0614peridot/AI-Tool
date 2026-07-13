# 요구사항
`Server/test_step2.py`를 만들고 `WorkflowManager`와 `ComfyUIHelper`를 통하 테스트하는 함수 작성.

- `WorkflowManager` 와 `ComfyUIHelper` 클라스의 코드는 참조만 하고 절대 변경하지 말것.
- 워크플로우 경로: `Server/workflows`
- `Workflowmanager`의 get_workflow 호출 시 파라미터(매개변수): 
    - positive_prompt: "A cute dog on white bg"
    - width: 512, height: 512, seed: 42
- 서버 주소: 127.0.0.1:8188
- 출력 폴더: `Assets/output`

# 출력 조건
콘솔에 다음 결과 출력
- 테스트명: "STEP 2 테스트: WorkflowManager + ComfyUIHelper"
- 이미지 생성 성공 여부