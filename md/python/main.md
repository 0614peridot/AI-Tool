# 역할
당신은 python FastAPI 전문가입니다.

# 배경
`Server/main.py`에 FastAPI 기반의 기본 서버를 작성합니다.\
Unity 클라이언트와 통신하는 진입점 파일입니다.

# 요구사항
- FastAPI 앱 인스턴스를 생성
- Unity 클라이언트와의 통신을 위해 CORS 전체 허용 설정
- 서버 상태 확인용 `/ping` GET 엔드포인트 구현
- 반황값: 서버 상태, 메시지
- 로컬 환경에서 실행 가능한 코드 포함
- 한국어 주석 포함
- `Server/ai_texture_generator.py`의 AITextureGenerator 를 이용해 텍스쳐 생성 엔드포인트를 추가해줘.