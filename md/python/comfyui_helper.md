# 요구사항
ComfyUI 통신 헬퍼 클래스 작성
사용자가 전송한 워크플로우를 이용해 이미지를 생성합니다.

## 작업 목표
`Server/modules/comfyui_helper.py`파일에 `ComfyUIHelper` 클래스를 작성해 주세요.

## 메서드(함수)
: 명시적으로 이름을 붙여서 다른데서 호출하기 쉽게 하기 위해
1. 메서드의 이름은 **generate_image** 입니다.
2. 메서드의 주요 기능은 워크플로우 ComfyUI에 전송 
3. 완료될 때까지 대기 (너무 오래 걸리면 에러)
4. 결과 이미지 다운로드 및 저장

## 조건
- 클래스 및 함수에는 설명 주석을 달고, 문구는 반드시 한글로 작성해 주세요.
- 워크플로우: `Server/workflows/texture_basic.json`
- 출력 폴더: `Assets/output`
