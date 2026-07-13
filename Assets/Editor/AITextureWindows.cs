using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// FastAPI 서버와 통신하여 AI 텍스쳐를 생성하고 결과를 미리보는 Unity 에디터 창입니다.
/// </summary>
public class AITextureWindows : EditorWindow
{
    /// <summary>
    /// 에디터 메뉴에 표시할 경로입니다.
    /// </summary>
    private const string MenuPath = "Tools/LLM Tools/AI Tool";

    /// <summary>
    /// AI 텍스쳐 서버의 기본 주소입니다.
    /// </summary>
    private const string ServerUrl = "http://localhost:8000";

    /// <summary>
    /// 텍스쳐 생성 요청 엔드포인트입니다.
    /// </summary>
    private const string TextureGenerateEndpoint = "/api/texture/generate";

    /// <summary>
    /// 워크플로우 목록 조회 엔드포인트입니다.
    /// </summary>
    private const string WorkflowListEndpoint = "/api/texture/workflows";

    /// <summary>
    /// 서버 워크플로우 파일이 저장된 프로젝트 내부 폴더 경로입니다.
    /// </summary>
    private const string WorkflowFolderRelativePath = "Server/workflows";

    /// <summary>
    /// 생성된 이미지를 Unity 에셋으로 가져올 폴더 경로입니다.
    /// </summary>
    private const string GeneratedTextureFolder = "Assets/GeneratedTextures";

    /// <summary>
    /// 워크플로우를 읽지 못했을 때 사용할 기본 템플릿 이름입니다.
    /// </summary>
    private const string DefaultWorkflowTemplate = "texture_basic";

    /// <summary>
    /// 프롬프트 입력의 기본 문구입니다.
    /// </summary>
    private const string DefaultPrompt = "귀여운 강아지 그려줘";

    /// <summary>
    /// 요청 타임아웃 시간(초)입니다.
    /// </summary>
    private const int RequestTimeoutSeconds = 120;

    /// <summary>
    /// 에디터 창의 최소 크기입니다.
    /// </summary>
    private static readonly Vector2 MinimumWindowSize = new Vector2(400f, 500f);

    /// <summary>
    /// 사용자가 입력하는 텍스쳐 설명 프롬프트입니다.
    /// </summary>
    [SerializeField] private string promptText = DefaultPrompt;

    /// <summary>
    /// 생성할 이미지의 가로 크기입니다.
    /// </summary>
    [SerializeField] private int imageWidth = 512;

    /// <summary>
    /// 생성할 이미지의 세로 크기입니다.
    /// </summary>
    [SerializeField] private int imageHeight = 512;

    /// <summary>
    /// LLM 프롬프트 보정 사용 여부입니다.
    /// </summary>
    [SerializeField] private bool useLlm = true;

    /// <summary>
    /// 드롭다운에 표시할 워크플로우 템플릿 목록입니다.
    /// </summary>
    [SerializeField] private string[] workflowTemplates = { DefaultWorkflowTemplate };

    /// <summary>
    /// 현재 선택된 워크플로우 템플릿 인덱스입니다.
    /// </summary>
    [SerializeField] private int selectedWorkflowIndex;

    /// <summary>
    /// 현재 상태를 사용자에게 보여주는 메시지입니다.
    /// </summary>
    [SerializeField] private string statusMessage = "워크플로우를 불러오는 중입니다.";

    /// <summary>
    /// 마지막으로 저장된 Unity 에셋 경로입니다.
    /// </summary>
    [SerializeField] private string savedAssetPath = string.Empty;

    /// <summary>
    /// 생성된 텍스쳐의 미리보기 에셋입니다.
    /// </summary>
    [SerializeField] private Texture2D previewTexture;

    /// <summary>
    /// 전체 UI 스크롤 위치입니다.
    /// </summary>
    private Vector2 windowScrollPosition;

    /// <summary>
    /// 상태 메시지 영역의 스크롤 위치입니다.
    /// </summary>
    private Vector2 statusScrollPosition;

    /// <summary>
    /// 미리보기 영역의 스크롤 위치입니다.
    /// </summary>
    private Vector2 previewScrollPosition;

    /// <summary>
    /// 현재 서버 요청이 진행 중인지 여부입니다.
    /// </summary>
    private bool isGenerating;

    /// <summary>
    /// 에디터 창을 열고 초기 상태를 준비합니다.
    /// </summary>
    [MenuItem(MenuPath)]
    private static void OpenWindow()
    {
        AITextureWindows window = GetWindow<AITextureWindows>();
        window.titleContent = new GUIContent("AI Tool");
        window.minSize = MinimumWindowSize;
        window.Show();
    }

    /// <summary>
    /// 창이 활성화될 때 기본 상태와 워크플로우 목록을 초기화합니다.
    /// </summary>
    private void OnEnable()
    {
        minSize = MinimumWindowSize;
        LoadWorkflowTemplates();
    }

    /// <summary>
    /// 에디터 창의 사용자 인터페이스를 그립니다.
    /// </summary>
    private void OnGUI()
    {
        windowScrollPosition = EditorGUILayout.BeginScrollView(windowScrollPosition);

        GUILayout.Space(8f);
        EditorGUILayout.LabelField("AI Texture Generator", EditorStyles.boldLabel);
        GUILayout.Space(8f);

        DrawPromptField();
        DrawWorkflowField();
        DrawSizeFields();
        DrawLlmToggle();
        DrawGenerateButton();
        DrawStatusSection();
        DrawSavedPathSection();
        DrawPreviewSection();

        EditorGUILayout.EndScrollView();
    }

    /// <summary>
    /// 프롬프트 입력 영역을 그립니다.
    /// </summary>
    private void DrawPromptField()
    {
        EditorGUILayout.LabelField("프롬프트", EditorStyles.label);
        promptText = EditorGUILayout.TextArea(promptText, GUILayout.MinHeight(80f));
        GUILayout.Space(8f);
    }

    /// <summary>
    /// 워크플로우 드롭다운을 그립니다.
    /// </summary>
    private void DrawWorkflowField()
    {
        EditorGUILayout.LabelField("워크플로우 템플릿", EditorStyles.label);
        selectedWorkflowIndex = EditorGUILayout.Popup(selectedWorkflowIndex, workflowTemplates);
        GUILayout.Space(8f);
    }

    /// <summary>
    /// 이미지 가로세로 슬라이더를 그립니다.
    /// </summary>
    private void DrawSizeFields()
    {
        EditorGUILayout.LabelField("이미지 크기", EditorStyles.label);
        imageWidth = EditorGUILayout.IntSlider("Width", imageWidth, 256, 2048);
        imageHeight = EditorGUILayout.IntSlider("Height", imageHeight, 256, 2048);
        GUILayout.Space(8f);
    }

    /// <summary>
    /// LLM 사용 여부 토글을 그립니다.
    /// </summary>
    private void DrawLlmToggle()
    {
        useLlm = EditorGUILayout.Toggle("LLM 사용", useLlm);
        GUILayout.Space(12f);
    }

    /// <summary>
    /// 이미지 생성 버튼을 그리고 클릭을 처리합니다.
    /// </summary>
    private void DrawGenerateButton()
    {
        using (new EditorGUI.DisabledScope(isGenerating))
        {
            if (GUILayout.Button("이미지 생성", GUILayout.Height(32f)))
            {
                _ = GenerateTextureAsync();
            }
        }

        GUILayout.Space(12f);
    }

    /// <summary>
    /// 상태 메시지 표시 영역을 그립니다.
    /// </summary>
    private void DrawStatusSection()
    {
        EditorGUILayout.LabelField("상태 메시지", EditorStyles.label);

        statusScrollPosition = EditorGUILayout.BeginScrollView(statusScrollPosition, GUILayout.Height(72f));
        EditorGUILayout.SelectableLabel(
            statusMessage,
            EditorStyles.textArea,
            GUILayout.ExpandHeight(true));
        EditorGUILayout.EndScrollView();

        GUILayout.Space(8f);
    }

    /// <summary>
    /// 저장된 에셋 경로 표시 영역을 그립니다.
    /// </summary>
    private void DrawSavedPathSection()
    {
        EditorGUILayout.LabelField("저장된 에셋 경로", EditorStyles.label);
        EditorGUILayout.SelectableLabel(
            string.IsNullOrWhiteSpace(savedAssetPath) ? "아직 생성된 에셋이 없습니다." : savedAssetPath,
            EditorStyles.textField,
            GUILayout.Height(36f));
        GUILayout.Space(8f);
    }

    /// <summary>
    /// 생성된 텍스쳐 미리보기 영역을 그립니다.
    /// </summary>
    private void DrawPreviewSection()
    {
        EditorGUILayout.LabelField("텍스쳐 미리보기", EditorStyles.label);

        if (previewTexture == null)
        {
            EditorGUILayout.HelpBox("생성된 텍스쳐가 아직 없습니다.", MessageType.Info);
            return;
        }

        Rect previewArea = GUILayoutUtility.GetRect(
            0f,
            10000f,
            160f,
            420f,
            GUILayout.ExpandWidth(true));

        GUI.Box(previewArea, GUIContent.none);

        float paddedWidth = Mathf.Max(1f, previewArea.width - 16f);
        float previewHeight = previewTexture.height * (paddedWidth / previewTexture.width);

        previewScrollPosition = GUI.BeginScrollView(
            previewArea,
            previewScrollPosition,
            new Rect(0f, 0f, paddedWidth, previewHeight + 8f));

        Rect textureRect = new Rect(0f, 0f, paddedWidth, previewHeight);
        EditorGUI.DrawPreviewTexture(textureRect, previewTexture, null, ScaleMode.ScaleToFit);

        GUI.EndScrollView();
    }

    /// <summary>
    /// 프로젝트의 워크플로우 폴더를 읽어 드롭다운 목록을 갱신합니다.
    /// </summary>
    private void LoadWorkflowTemplates()
    {
        string workflowDirectory = Path.Combine(Directory.GetCurrentDirectory(), WorkflowFolderRelativePath);

        try
        {
            if (!Directory.Exists(workflowDirectory))
            {
                SetWorkflowFallback("워크플로우 폴더를 찾지 못해 기본 템플릿을 사용합니다.");
                return;
            }

            string[] templates = Directory
                .GetFiles(workflowDirectory, "*.json", SearchOption.TopDirectoryOnly)
                .Select(Path.GetFileNameWithoutExtension)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct()
                .OrderBy(name => name)
                .ToArray();

            if (templates.Length == 0)
            {
                SetWorkflowFallback("워크플로우 파일이 없어 기본 템플릿을 사용합니다.");
                return;
            }

            workflowTemplates = templates;
            selectedWorkflowIndex = Mathf.Clamp(Array.IndexOf(workflowTemplates, DefaultWorkflowTemplate), 0, workflowTemplates.Length - 1);
            statusMessage = $"워크플로우 {workflowTemplates.Length}개를 불러왔습니다. 기준 폴더: {WorkflowFolderRelativePath}";
            Repaint();
        }
        catch (Exception exception)
        {
            SetWorkflowFallback($"워크플로우 목록을 불러오지 못했습니다. 기본 템플릿을 사용합니다.\n오류: {exception.Message}");
        }
    }

    /// <summary>
    /// 워크플로우 목록 로드 실패 시 기본 템플릿 상태로 되돌립니다.
    /// </summary>
    /// <param name="message">사용자에게 보여줄 상태 메시지입니다.</param>
    private void SetWorkflowFallback(string message)
    {
        workflowTemplates = new[] { DefaultWorkflowTemplate };
        selectedWorkflowIndex = 0;
        statusMessage = $"{message}\n워크플로우 엔드포인트: {ServerUrl}{WorkflowListEndpoint}";
        Repaint();
    }

    /// <summary>
    /// 현재 선택된 옵션으로 텍스쳐 생성 요청을 보내고 결과를 가져옵니다.
    /// </summary>
    private async Task GenerateTextureAsync()
    {
        if (isGenerating)
        {
            return;
        }

        isGenerating = true;
        statusMessage = "AI 텍스쳐 생성 요청을 전송하는 중입니다.";
        Repaint();

        try
        {
            AITextureGenerateRequest request = new AITextureGenerateRequest
            {
                prompt = string.IsNullOrWhiteSpace(promptText) ? DefaultPrompt : promptText.Trim(),
                width = imageWidth,
                height = imageHeight,
                template = GetSelectedWorkflowTemplate(),
                use_llm = useLlm,
            };

            AITextureGenerateResponse response = await SendGenerateRequestAsync(request);
            if (response == null)
            {
                statusMessage = "서버 응답을 해석하지 못했습니다.";
                return;
            }

            if (!response.success)
            {
                string serverError = string.IsNullOrWhiteSpace(response.error)
                    ? "서버에서 생성에 실패했습니다."
                    : response.error;
                statusMessage = $"텍스쳐 생성 실패\n{serverError}";
                return;
            }

            if (string.IsNullOrWhiteSpace(response.image_path))
            {
                statusMessage = "서버 응답에 이미지 경로가 없습니다.";
                return;
            }

            string importedAssetPath = ImportGeneratedTexture(response.image_path);
            if (string.IsNullOrWhiteSpace(importedAssetPath))
            {
                statusMessage = "이미지를 Unity 에셋으로 가져오지 못했습니다.";
                return;
            }

            savedAssetPath = importedAssetPath;
            previewTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(importedAssetPath);
            statusMessage = $"텍스쳐 생성 완료\n저장 경로: {savedAssetPath}";
        }
        catch (Exception exception)
        {
            statusMessage = $"텍스쳐 생성 중 오류가 발생했습니다.\n{exception.Message}";
        }
        finally
        {
            isGenerating = false;
            Repaint();
        }
    }

    /// <summary>
    /// FastAPI 서버로 텍스쳐 생성 요청을 보내고 응답을 반환합니다.
    /// </summary>
    /// <param name="request">서버로 전송할 텍스쳐 생성 요청 데이터입니다.</param>
    /// <returns>서버 응답 데이터입니다.</returns>
    private static async Task<AITextureGenerateResponse> SendGenerateRequestAsync(AITextureGenerateRequest request)
    {
        string requestJson = JsonUtility.ToJson(request);
        byte[] requestBody = Encoding.UTF8.GetBytes(requestJson);

        using (var webRequest = new UnityWebRequest($"{ServerUrl}{TextureGenerateEndpoint}", UnityWebRequest.kHttpVerbPOST))
        {
            webRequest.uploadHandler = new UploadHandlerRaw(requestBody);
            webRequest.downloadHandler = new DownloadHandlerBuffer();
            webRequest.timeout = RequestTimeoutSeconds;
            webRequest.SetRequestHeader("Content-Type", "application/json");

            UnityWebRequestAsyncOperation operation = webRequest.SendWebRequest();
            while (!operation.isDone)
            {
                await Task.Yield();
            }

            if (webRequest.result != UnityWebRequest.Result.Success)
            {
                string errorMessage = string.IsNullOrWhiteSpace(webRequest.error)
                    ? "서버 요청에 실패했습니다."
                    : webRequest.error;
                throw new InvalidOperationException(errorMessage);
            }

            string responseText = webRequest.downloadHandler != null ? webRequest.downloadHandler.text : string.Empty;
            if (string.IsNullOrWhiteSpace(responseText))
            {
                throw new InvalidOperationException("서버 응답 본문이 비어 있습니다.");
            }

            AITextureGenerateResponse response = JsonUtility.FromJson<AITextureGenerateResponse>(responseText);
            if (response == null)
            {
                throw new InvalidOperationException("서버 응답 JSON을 변환하지 못했습니다.");
            }

            return response;
        }
    }

    /// <summary>
    /// 서버가 반환한 이미지 파일을 Unity Assets 폴더에 복사하고 임포트합니다.
    /// </summary>
    /// <param name="sourceImagePath">서버가 반환한 원본 이미지 경로입니다.</param>
    /// <returns>Unity가 인식하는 에셋 상대 경로입니다.</returns>
    private static string ImportGeneratedTexture(string sourceImagePath)
    {
        string fullSourcePath = Path.GetFullPath(sourceImagePath);
        if (!File.Exists(fullSourcePath))
        {
            throw new FileNotFoundException("생성된 이미지 파일을 찾지 못했습니다.", fullSourcePath);
        }

        string projectRoot = Path.GetFullPath(Directory.GetCurrentDirectory());
        string assetsAbsolutePath = Path.Combine(projectRoot, "Assets");
        string normalizedAssetsPath = Path.GetFullPath(assetsAbsolutePath);
        string normalizedSourcePath = Path.GetFullPath(fullSourcePath);

        if (normalizedSourcePath.StartsWith(normalizedAssetsPath, StringComparison.OrdinalIgnoreCase))
        {
            string assetRelativePath = $"Assets{normalizedSourcePath.Substring(normalizedAssetsPath.Length).Replace('\\', '/')}";
            AssetDatabase.ImportAsset(assetRelativePath, ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.Refresh();
            return assetRelativePath;
        }

        EnsureGeneratedTextureFolderExists(projectRoot);

        string fileExtension = Path.GetExtension(fullSourcePath);
        string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(fullSourcePath);
        string destinationAssetPath = AssetDatabase.GenerateUniqueAssetPath(
            $"{GeneratedTextureFolder}/{fileNameWithoutExtension}{fileExtension}");
        string destinationAbsolutePath = Path.Combine(projectRoot, destinationAssetPath.Replace('/', Path.DirectorySeparatorChar));

        File.Copy(fullSourcePath, destinationAbsolutePath, false);

        AssetDatabase.ImportAsset(destinationAssetPath, ImportAssetOptions.ForceSynchronousImport);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        return destinationAssetPath;
    }

    /// <summary>
    /// 생성 이미지 저장용 Assets 폴더가 없으면 생성합니다.
    /// </summary>
    /// <param name="projectRoot">Unity 프로젝트 루트 절대 경로입니다.</param>
    private static void EnsureGeneratedTextureFolderExists(string projectRoot)
    {
        string generatedFolderAbsolutePath = Path.Combine(projectRoot, GeneratedTextureFolder.Replace('/', Path.DirectorySeparatorChar));
        if (!Directory.Exists(generatedFolderAbsolutePath))
        {
            Directory.CreateDirectory(generatedFolderAbsolutePath);
        }
    }

    /// <summary>
    /// 현재 드롭다운에서 선택된 워크플로우 이름을 반환합니다.
    /// </summary>
    /// <returns>선택된 워크플로우 이름입니다.</returns>
    private string GetSelectedWorkflowTemplate()
    {
        if (workflowTemplates == null || workflowTemplates.Length == 0)
        {
            return DefaultWorkflowTemplate;
        }

        selectedWorkflowIndex = Mathf.Clamp(selectedWorkflowIndex, 0, workflowTemplates.Length - 1);
        return workflowTemplates[selectedWorkflowIndex];
    }

    /// <summary>
    /// 텍스쳐 생성 요청 본문을 표현하는 데이터 구조입니다.
    /// </summary>
    [Serializable]
    private class AITextureGenerateRequest
    {
        /// <summary>
        /// 사용자가 입력한 프롬프트입니다.
        /// </summary>
        public string prompt;

        /// <summary>
        /// 생성할 이미지의 가로 크기입니다.
        /// </summary>
        public int width;

        /// <summary>
        /// 생성할 이미지의 세로 크기입니다.
        /// </summary>
        public int height;

        /// <summary>
        /// 서버에서 사용할 워크플로우 템플릿 이름입니다.
        /// </summary>
        public string template;

        /// <summary>
        /// LLM 보정 사용 여부입니다.
        /// </summary>
        public bool use_llm;
    }

    /// <summary>
    /// 텍스쳐 생성 응답 본문을 표현하는 데이터 구조입니다.
    /// </summary>
    [Serializable]
    private class AITextureGenerateResponse
    {
        /// <summary>
        /// 생성 성공 여부입니다.
        /// </summary>
        public bool success;

        /// <summary>
        /// 서버가 저장한 이미지 파일 경로입니다.
        /// </summary>
        public string image_path;

        /// <summary>
        /// 서버가 반환한 오류 메시지입니다.
        /// </summary>
        public string error;
    }
}
