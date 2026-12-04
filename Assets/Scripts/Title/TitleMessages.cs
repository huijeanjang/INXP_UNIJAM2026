/// <summary>
/// 타이틀 화면 안내 문구 모음 (닉네임, 탈퇴 등)
/// </summary>
public static class TitleMessages
{
    // 닉네임
    public const string NicknameEmpty = "닉네임을 입력해주세요";
    public const string NicknameTooLong = "닉네임은 20자 이하로 입력해주세요";
    public const string NicknameDuplicated = "이미 사용 중인 닉네임이에요";
    public const string NicknameInvalid = "사용할 수 없는 닉네임이에요";
    public const string NicknameFail = "닉네임 변경에 실패했어요\n잠시 후 다시 시도해주세요";

    // 플레이 데이터 삭제
    public const string ResetDataConfirm = "플레이 데이터를 삭제하시겠어요?\n스테이지 기록, 랭킹 점수, 진행 상황이 초기화되며 되돌릴 수 없어요";
    public const string ResetDataDone = "플레이 데이터가 삭제되었어요";
    public const string ResetDataFail = "플레이 데이터 삭제에 실패했어요\n잠시 후 다시 시도해주세요";

    // 탈퇴
    public const string WithdrawConfirm = "정말 탈퇴하시겠어요?\n모든 플레이 기록과 랭킹이 삭제되며 되돌릴 수 없어요";
    public const string WithdrawFail = "탈퇴에 실패했어요\n잠시 후 다시 시도해주세요";
    public const string WithdrawTestAccount = "테스트 계정은 탈퇴할 수 없어요";
}
