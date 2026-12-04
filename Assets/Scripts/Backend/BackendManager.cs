using UnityEngine;
using BackEnd;

public class BackendManager : MonoBehaviour
{
    void Start()
    {
        // 타이틀 씬에 다시 들어올 때 재초기화로 로그인 상태가 흔들리지 않도록 1회만 초기화
        if (Backend.IsInitialized)
            return;

        var bro = Backend.Initialize(); // 뒤끝 초기화

        // 뒤끝 초기화에 대한 응답값
        if (bro.IsSuccess())
        {
            Debug.Log("초기화 성공 : " + bro); // 성공일 경우 statusCode 204 Success
        }
        else
        {
            Debug.LogError("초기화 실패 : " + bro); // 실패일 경우 statusCode 400대 에러 발생
        }

        Test();
    }
    

    void Test()
    {
        //BackendLogin.Instance.CustomSignUp("user1","1234"); // 뒤끝 회원가입

        //BackendLogin.Instance.CustomLogin("user1", "1234"); // 로그인 테스트

        //BackendLogin.Instance.CustomSignUp("user3","1234"); // 뒤끝 회원가입
        //BackendLogin.Instance.CustomLogin("user1", "1234"); // 로그인 테스트
        //BackendLogin.Instance.UpdateNickname("user1"); // 닉네임 변경

        //BackendLogin.Instance.UpdateNickname("원하는 이름"); // 닉네임 변겅

        //BackendGameData.Instance.GameDataInsert(); // 게임 정보 삽입

        //BackendGameData.Instance.GameDataGet(); // 게임 정보 조회

        //BackendGameData.Instance.UpdateScoreToBackend(); // 최종 점수 전송

        //BackendRank.Instance.RankInsert(100); // 랭킹 삽입

        //BackendRank.Instance.RankGet(); // 랭킹 조회


        Debug.Log("테스트를 종료합니다.");
    }
}
