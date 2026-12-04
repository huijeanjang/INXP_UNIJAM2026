using System;
using UnityEngine;

/// <summary>
/// 계정 관련 처리 묶음 (구글/테스트 로그인, 로그아웃, 탈퇴)
/// 뒤끝 호출은 BackendLogin, 구글 로그인/로그아웃 연동은 여기서 담당
/// </summary>
public static class AccountService
{
    // 팀 공용 테스트 계정
    private const string TestAccountId = "user1";
    private const string TestAccountPassword = "1234";

    public static bool IsTestAccount => BackendLogin.GetSavedLoginType() == BackendLogin.LoginType.Custom;

    /// <summary>
    /// 구글 로그인 요청 - 성공 시 onToken으로 구글 토큰 전달
    /// 콜백은 메인 스레드가 아닐 수 있으므로 onToken 안에서 Unity API를 직접 호출하지 말 것
    /// </summary>
    public static void RequestGoogleLogin(Action<string> onToken)
    {
        TheBackend.ToolKit.GoogleLogin.Android.GoogleLogin((isSuccess, errorMessage, token) =>
        {
            if (!isSuccess)
            {
                Debug.LogError(errorMessage);
                return;
            }

            onToken?.Invoke(token);
        });
    }

    public static bool TestLogin()
    {
        return BackendLogin.Instance.CustomLogin(TestAccountId, TestAccountPassword);
    }

    /// <summary>
    /// 로그아웃 - 뒤끝 로그아웃 + 로그인 종류 기록 삭제 → 다음 실행 시 자동 로그인되지 않음
    /// 구글 로그아웃은 결과를 기다리지 않음
    /// </summary>
    public static void Logout()
    {
        if (BackendLogin.GetSavedLoginType() == BackendLogin.LoginType.Google)
            SignOutGoogle();

        BackendLogin.Instance.Logout();
    }

    /// <summary>
    /// 탈퇴 - 뒤끝 탈퇴 → 구글 로그아웃 → 기기 데이터 초기화
    /// 뒤끝 탈퇴가 실패하면 아무것도 바꾸지 않고 false
    /// </summary>
    public static bool Withdraw()
    {
        // 구글 로그아웃 여부 판단에 필요하므로 탈퇴(기록 삭제) 전에 미리 확인
        bool wasGoogleLogin = BackendLogin.GetSavedLoginType() == BackendLogin.LoginType.Google;

        if (!BackendLogin.Instance.WithdrawAccount())
            return false;

        if (wasGoogleLogin)
            SignOutGoogle();

        GameManager.Instance.ResetAllData();
        return true;
    }

    // 구글 계정 선택 상태도 해제해야 다음 로그인 때 계정을 다시 고를 수 있음
    private static void SignOutGoogle()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        TheBackend.ToolKit.GoogleLogin.Android.GoogleSignOut(GoogleSignOutCallback);
#endif
    }

    private static void GoogleSignOutCallback(bool isSuccess, string error)
    {
        // 결과만 기록 (메인 스레드가 아닐 수 있어 Unity API 호출 금지)
        if (isSuccess)
            Debug.Log("구글 로그아웃 성공");
        else
            Debug.LogWarning("구글 로그아웃 에러 응답 발생 : " + error);
    }
}
