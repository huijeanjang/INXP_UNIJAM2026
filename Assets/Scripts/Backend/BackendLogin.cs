using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BackEnd; // 뒤끝 SDK namespace

/// <summary>
/// 뒤끝 로그인 관리 클래스
/// </summary>
public class BackendLogin
{
    private static BackendLogin _instance = null;

    // 싱글톤 인스턴스 
    public static BackendLogin Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = new BackendLogin();
            }

            return _instance;
        }
    }

    public static bool IsLoggedIn()
    {
        return Backend.IsLogin;
    }

    /// <summary>
    /// 현재 로그인 계정의 뒤끝 닉네임을 반환합니다. 미설정 시 빈 문자열입니다.
    /// </summary>
    public static string GetBackendNickname()
    {
        if (!IsLoggedIn())
            return string.Empty;

        if (!string.IsNullOrWhiteSpace(Backend.UserNickName))
            return Backend.UserNickName.Trim();

        var bro = Backend.BMember.GetUserInfo();
        if (!bro.IsSuccess())
        {
            Debug.LogWarning("[BackendLogin] GetUserInfo 실패 — 닉네임 확인 불가: " + bro);
            return string.Empty;
        }

        return ExtractNickname(bro.GetReturnValuetoJSON()?["row"]);
    }

    /// <summary>
    /// 현재 로그인 계정에 뒤끝 닉네임이 설정되어 있는지 확인합니다.
    /// </summary>
    public static bool HasBackendNickname()
    {
        return !string.IsNullOrWhiteSpace(GetBackendNickname());
    }

    static string ExtractNickname(LitJson.JsonData row)
    {
        if (row == null)
            return string.Empty;

        try
        {
            var nickname = row["nickname"]?.ToString()?.Trim();
            if (string.IsNullOrEmpty(nickname) || nickname == "null")
                return string.Empty;

            return nickname;
        }
        catch (System.Collections.Generic.KeyNotFoundException)
        {
            return string.Empty;
        }
    }

    // 회원가입 
    public void CustomSignUp(string id, string pw)
    {
        Debug.Log("회원가입을 요청합니다.");

        var bro = Backend.BMember.CustomSignUp(id, pw);

        if (bro.IsSuccess())
        {
            Debug.Log("회원가입에 성공했습니다. : " + bro);
        }
        else
        {
            Debug.LogError("회원가입에 실패했습니다. : " + bro);
        }
    }

    // 로그인 종류 기록 (자동 로그인 판단용)

    public enum LoginType
    {
        None = 0,
        Google = 1,
        Custom = 2, // 테스트 로그인
    }

    private const string LoginTypePrefsKey = "Backend.LastLoginType";

    /// <summary>마지막으로 성공한 로그인 종류를 기기에 저장 (메인 스레드에서 호출)</summary>
    public static void SaveLoginType(LoginType type)
    {
        PlayerPrefs.SetInt(LoginTypePrefsKey, (int)type);
        PlayerPrefs.Save();
    }

    public static LoginType GetSavedLoginType()
    {
        return (LoginType)PlayerPrefs.GetInt(LoginTypePrefsKey, (int)LoginType.None);
    }

    public static void ClearSavedLoginType()
    {
        PlayerPrefs.DeleteKey(LoginTypePrefsKey);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// 구글 토큰으로 뒤끝 페더레이션 로그인, 성공 시 로그인 종류를 Google로 기록 (메인 스레드에서 호출)
    /// </summary>
    public bool GoogleFederationLogin(string googleToken)
    {
        var bro = Backend.BMember.AuthorizeFederation(googleToken, FederationType.Google);
        if (!bro.IsSuccess())
        {
            Debug.LogError("[BackendLogin] 뒤끝 구글 페더레이션 로그인 실패 : " + bro);
            return false;
        }

        Debug.Log("[BackendLogin] 뒤끝 구글 페더레이션 로그인 성공 : " + bro);
        SaveLoginType(LoginType.Google);
        return true;
    }

    /// <summary>
    /// 뒤끝 로그아웃 - 저장된 토큰과 로그인 종류 기록을 지워 다음 실행 시 자동 로그인 방지
    /// 서버 요청이 실패해도 로그인 종류 기록은 지우므로 자동 로그인은 막힘
    /// </summary>
    public void Logout()
    {
        ClearSavedLoginType();

        if (!IsLoggedIn())
            return;

        var bro = Backend.BMember.Logout();
        if (bro.IsSuccess())
            Debug.Log("[BackendLogin] 로그아웃 성공 : " + bro);
        else
            Debug.LogWarning("[BackendLogin] 로그아웃 요청 실패 (로컬 기록은 삭제함) : " + bro);
    }

    /// <summary>
    /// 회원 탈퇴 (즉시 탈퇴) - 성공 시 로그인 종류 기록도 삭제
    /// 실패하면 계정과 기록은 그대로 유지
    /// </summary>
    public bool WithdrawAccount()
    {
        if (!IsLoggedIn())
        {
            Debug.LogWarning("[BackendLogin] 로그인 상태가 아니라 탈퇴할 수 없음");
            return false;
        }

        var bro = Backend.BMember.WithdrawAccount();
        if (!bro.IsSuccess())
        {
            Debug.LogError("[BackendLogin] 회원 탈퇴 실패 : " + bro);
            return false;
        }

        Debug.Log("[BackendLogin] 회원 탈퇴 성공 : " + bro);
        ClearSavedLoginType();
        return true;
    }

    // 로그인 (테스트용 커스텀 계정) — 자동 로그인 대상이 아니도록 Custom으로 기록
    public bool CustomLogin(string id, string pw)
    {
        Debug.Log("로그인을 요청합니다.");

        var bro = Backend.BMember.CustomLogin(id, pw);

        if (bro.IsSuccess())
        {
            Debug.Log("로그인이 성공했습니다. : " + bro);
            SaveLoginType(LoginType.Custom);
            return true;
        }

        Debug.LogError("로그인이 실패했습니다. : " + bro);
        return false;
    }

    /// <summary>
    /// 기기에 저장된 뒤끝 토큰으로 자동 로그인합.
    /// 구글 페더레이션/커스텀 로그인 성공 시 SDK가 토큰을 기기에 저장하므로, 이전에 로그인한 적이 있으면 true
    /// 토큰이 없거나 만료되었거나 네트워크 오류면 false
    /// </summary>
    public bool TryAutoLogin()
    {
        if (!Backend.IsInitialized)
        {
            Debug.LogWarning("[BackendLogin] 뒤끝 초기화 전이라 자동 로그인을 건너뜁니다.");
            return false;
        }

        if (IsLoggedIn())
            return true;

        // 커스텀(테스트) 로그인도 SDK가 토큰을 저장하므로, 마지막 로그인이 구글일 때만 자동 로그인
        if (GetSavedLoginType() != LoginType.Google)
        {
            Debug.Log("[BackendLogin] 마지막 로그인이 구글이 아니라 자동 로그인을 건너뜁니다.");
            return false;
        }

        var bro = Backend.BMember.LoginWithTheBackendToken();
        if (bro.IsSuccess())
        {
            Debug.Log("[BackendLogin] 자동 로그인 성공 : " + bro);
            return true;
        }

        Debug.Log("[BackendLogin] 자동 로그인 실패 (수동 로그인 필요) : " + bro);
        return false;
    }

    /// <summary>
    /// 로그인된 계정의 닉네임을 변경합니다. 결과는 반환값으로 확인할 수 있습니다.
    /// </summary>
    public BackendReturnObject UpdateNickname(string nickname)
    {
        Debug.Log("닉네임 변경을 요청합니다.");

        var bro = Backend.BMember.UpdateNickname(nickname);

        if (bro.IsSuccess())
        {
            Debug.Log("닉네임 변경에 성공했습니다 : " + bro);
        }
        else
        {
            Debug.LogError("닉네임 변경에 실패했습니다 : " + bro);
        }

        return bro;
    }
}
