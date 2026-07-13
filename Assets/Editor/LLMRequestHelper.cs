using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// FastAPI 기반 LLM 엔드포인트와 통신하기 위한 Unity 에디터 공통 헬퍼 클래스입니다.
/// </summary>
public static class LLMRequestHelper
{
    /// <summary>
    /// LLM 요청을 전송할 서버 엔드포인트 주소입니다.
    /// </summary>
    private const string EndpointUrl = "http://localhost:8000/api/llm/ask";

    /// <summary>
    /// 시스템 프롬프트와 사용자 프롬프트만 사용하는 기본 텍스트 요청을 전송합니다.
    /// </summary>
    /// <param name="systemPrompt">모델 동작을 정의하는 시스템 프롬프트입니다.</param>
    /// <param name="userPrompt">사용자 요청 내용을 담는 프롬프트입니다.</param>
    /// <param name="onSuccess">응답 텍스트 수신 시 호출되는 성공 콜백입니다.</param>
    /// <param name="onError">요청 실패 또는 빈 응답 발생 시 호출되는 에러 콜백입니다.</param>
    public static void SendRequest(
        string systemPrompt,
        string userPrompt,
        Action<string> onSuccess,
        Action<string> onError)
    {
        LLMRequest request = LLMRequest.CreateTextRequest(systemPrompt, userPrompt);
        _ = SendRequestAsync(request, onSuccess, onError);
    }

    /// <summary>
    /// 텍스트와 이미지 등 복합 입력을 포함할 수 있는 LLM 요청을 전송합니다.
    /// </summary>
    /// <param name="request">전송할 LLM 요청 데이터입니다.</param>
    /// <param name="onSuccess">응답 텍스트 수신 시 호출되는 성공 콜백입니다.</param>
    /// <param name="onError">요청 실패 또는 빈 응답 발생 시 호출되는 에러 콜백입니다.</param>
    public static void SendRequest(
        LLMRequest request,
        Action<string> onSuccess,
        Action<string> onError)
    {
        _ = SendRequestAsync(request, onSuccess, onError);
    }

    /// <summary>
    /// LLM 서버 요청을 비동기로 처리하고 결과를 콜백으로 전달합니다.
    /// </summary>
    /// <param name="request">전송할 LLM 요청 데이터입니다.</param>
    /// <param name="onSuccess">응답 텍스트 수신 시 호출되는 성공 콜백입니다.</param>
    /// <param name="onError">요청 실패 또는 빈 응답 발생 시 호출되는 에러 콜백입니다.</param>
    /// <returns>비동기 요청 작업입니다.</returns>
    private static async Task SendRequestAsync(
        LLMRequest request,
        Action<string> onSuccess,
        Action<string> onError)
    {
        if (request == null)
        {
            InvokeOnEditorThread(() => onError?.Invoke("LLM 요청 데이터가 비어 있습니다."));
            return;
        }

        string requestJson = JsonUtility.ToJson(request);
        byte[] requestBody = Encoding.UTF8.GetBytes(requestJson);

        using (var webRequest = new UnityWebRequest(EndpointUrl, UnityWebRequest.kHttpVerbPOST))
        {
            webRequest.uploadHandler = new UploadHandlerRaw(requestBody);
            webRequest.downloadHandler = new DownloadHandlerBuffer();
            webRequest.SetRequestHeader("Content-Type", "application/json");

            UnityWebRequestAsyncOperation operation = webRequest.SendWebRequest();
            while (!operation.isDone)
            {
                await Task.Yield();
            }

            if (webRequest.result != UnityWebRequest.Result.Success)
            {
                string errorMessage = string.IsNullOrWhiteSpace(webRequest.error)
                    ? "LLM 서버 요청에 실패했습니다."
                    : webRequest.error;

                InvokeOnEditorThread(() => onError?.Invoke(errorMessage));
                return;
            }

            string rawResponse = webRequest.downloadHandler != null
                ? webRequest.downloadHandler.text
                : string.Empty;

            if (string.IsNullOrWhiteSpace(rawResponse))
            {
                InvokeOnEditorThread(() => onError?.Invoke("LLM 서버 응답이 비어 있습니다."));
                return;
            }

            string responseText = ExtractResponseText(rawResponse, out string responseError);

            if (string.IsNullOrWhiteSpace(responseText))
            {
                string errorMessage = string.IsNullOrWhiteSpace(responseError)
                    ? "LLM 응답 텍스트가 비어 있습니다."
                    : responseError;

                InvokeOnEditorThread(() => onError?.Invoke(errorMessage));
                return;
            }

            InvokeOnEditorThread(() => onSuccess?.Invoke(responseText));
        }
    }

    /// <summary>
    /// 에디터 스레드에서 안전하게 콜백을 실행합니다.
    /// </summary>
    /// <param name="callback">실행할 콜백입니다.</param>
    private static void InvokeOnEditorThread(Action callback)
    {
        if (callback == null)
        {
            return;
        }

        EditorApplication.delayCall += () => callback.Invoke();
    }

    /// <summary>
    /// 서버 원본 응답에서 실제 텍스트를 추출합니다.
    /// JSON 응답과 순수 텍스트 응답을 모두 처리합니다.
    /// </summary>
    /// <param name="rawResponse">서버가 반환한 원본 응답 문자열입니다.</param>
    /// <param name="errorMessage">응답에 텍스트가 없을 때 사용할 에러 메시지입니다.</param>
    /// <returns>추출된 응답 텍스트입니다.</returns>
    private static string ExtractResponseText(string rawResponse, out string errorMessage)
    {
        errorMessage = string.Empty;

        try
        {
            LLMResponse response = JsonUtility.FromJson<LLMResponse>(rawResponse);
            if (response == null)
            {
                return rawResponse.Trim().Trim('"');
            }

            string responseText = response.GetResponseText();
            if (!string.IsNullOrWhiteSpace(responseText))
            {
                return responseText;
            }

            if (!string.IsNullOrWhiteSpace(response.error))
            {
                errorMessage = response.error;
            }

            return string.Empty;
        }
        catch (ArgumentException)
        {
            return rawResponse.Trim().Trim('"');
        }
    }
}

/// <summary>
/// LLM 요청 본문 전체를 표현하는 데이터 구조입니다.
/// 시스템 프롬프트와 사용자 프롬프트를 메시지 목록으로 구성하여 텍스트와 이미지 입력을 함께 담을 수 있습니다.
/// </summary>
[Serializable]
public class LLMRequest
{
    /// <summary>
    /// 대화 메시지 목록입니다.
    /// </summary>
    public List<LLMMessage> messages = new List<LLMMessage>();

    /// <summary>
    /// 시스템 프롬프트와 사용자 프롬프트만 포함하는 기본 요청을 생성합니다.
    /// </summary>
    /// <param name="systemPrompt">모델 동작을 정의하는 시스템 프롬프트입니다.</param>
    /// <param name="userPrompt">사용자 요청 내용을 담는 프롬프트입니다.</param>
    /// <returns>기본 텍스트 요청 데이터입니다.</returns>
    public static LLMRequest CreateTextRequest(string systemPrompt, string userPrompt)
    {
        var request = new LLMRequest();

        if (!string.IsNullOrWhiteSpace(systemPrompt))
        {
            request.messages.Add(LLMMessage.CreateTextMessage("system", systemPrompt));
        }

        if (!string.IsNullOrWhiteSpace(userPrompt))
        {
            request.messages.Add(LLMMessage.CreateTextMessage("user", userPrompt));
        }

        return request;
    }
}

/// <summary>
/// LLM 대화의 개별 메시지를 표현하는 데이터 구조입니다.
/// </summary>
[Serializable]
public class LLMMessage
{
    /// <summary>
    /// 메시지 역할입니다. 예: system, user
    /// </summary>
    public string role;

    /// <summary>
    /// 메시지 본문 목록입니다. 텍스트와 이미지 URL 같은 복합 데이터를 함께 담을 수 있습니다.
    /// </summary>
    public List<LLMContentPart> content = new List<LLMContentPart>();

    /// <summary>
    /// 텍스트만 포함된 메시지를 생성합니다.
    /// </summary>
    /// <param name="role">메시지 역할입니다.</param>
    /// <param name="text">메시지 텍스트입니다.</param>
    /// <returns>텍스트 메시지 데이터입니다.</returns>
    public static LLMMessage CreateTextMessage(string role, string text)
    {
        return new LLMMessage
        {
            role = role,
            content = new List<LLMContentPart>
            {
                LLMContentPart.CreateTextPart(text),
            },
        };
    }
}

/// <summary>
/// LLM 메시지의 개별 콘텐츠 조각을 표현하는 데이터 구조입니다.
/// 텍스트와 이미지 URL 입력을 구분하여 확장 가능하게 사용합니다.
/// </summary>
[Serializable]
public class LLMContentPart
{
    /// <summary>
    /// 콘텐츠 종류입니다. 예: text, image_url
    /// </summary>
    public string type;

    /// <summary>
    /// 텍스트 콘텐츠 값입니다.
    /// </summary>
    public string text;

    /// <summary>
    /// 이미지 URL 콘텐츠 값입니다.
    /// </summary>
    public LLMImageUrl image_url;

    /// <summary>
    /// 텍스트 콘텐츠 조각을 생성합니다.
    /// </summary>
    /// <param name="text">텍스트 값입니다.</param>
    /// <returns>텍스트 콘텐츠 조각입니다.</returns>
    public static LLMContentPart CreateTextPart(string text)
    {
        return new LLMContentPart
        {
            type = "text",
            text = text,
        };
    }

    /// <summary>
    /// 이미지 URL 콘텐츠 조각을 생성합니다.
    /// </summary>
    /// <param name="url">이미지 URL입니다.</param>
    /// <returns>이미지 URL 콘텐츠 조각입니다.</returns>
    public static LLMContentPart CreateImagePart(string url)
    {
        return new LLMContentPart
        {
            type = "image_url",
            image_url = new LLMImageUrl
            {
                url = url,
            },
        };
    }
}

/// <summary>
/// 이미지 입력용 URL 정보를 표현하는 데이터 구조입니다.
/// </summary>
[Serializable]
public class LLMImageUrl
{
    /// <summary>
    /// 서버가 참조할 이미지 URL입니다.
    /// </summary>
    public string url;
}

/// <summary>
/// LLM 서버 응답을 표현하는 데이터 구조입니다.
/// 여러 응답 필드 이름을 유연하게 수용하기 위해 대표 필드를 함께 정의합니다.
/// </summary>
[Serializable]
public class LLMResponse
{
    /// <summary>
    /// 기본 응답 텍스트 필드입니다.
    /// </summary>
    public string text;

    /// <summary>
    /// 대체 응답 텍스트 필드입니다.
    /// </summary>
    public string response;

    /// <summary>
    /// 추가 대체 응답 텍스트 필드입니다.
    /// </summary>
    public string message;

    /// <summary>
    /// 서버 에러 메시지 필드입니다.
    /// </summary>
    public string error;

    /// <summary>
    /// 응답 객체에서 실제 사용할 텍스트를 우선순위에 따라 반환합니다.
    /// </summary>
    /// <returns>사용 가능한 응답 텍스트입니다.</returns>
    public string GetResponseText()
    {
        if (!string.IsNullOrWhiteSpace(text))
        {
            return text;
        }

        if (!string.IsNullOrWhiteSpace(response))
        {
            return response;
        }

        if (!string.IsNullOrWhiteSpace(message))
        {
            return message;
        }

        return string.Empty;
    }
}
