# 역할
당신은 Unity C# 에디터 툴 전문가입니다.

# 요구사항
- 파일: Assets/Editor/OrganizeAssetsTool.cs
- 선택된 에셋들을 타입에 따라 하위 폴더로 자동 이동
- 타입, 폴더 매핑: 
    FBX -> Assets/Meshes
    Texture2D -> Assets/Textures
    AudioClip -> Assets/Audio
    AnimationClip -> Assets/Animations
    Material -> Assets/Materials
- 대상 폴더가 없으면 폴더 자동 생성
- 폴더를 먼저 만들고 에셋을 하위 폴더로 이동시키기
