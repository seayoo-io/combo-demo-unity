using UnityEngine;

namespace ComboAdventure
{
    // Optional host configuration. Do not infer ad placements from manual input history.
    [CreateAssetMenu(fileName = "AdventureSdkSettings", menuName = "Combo/Adventure SDK Settings")]
    public sealed class AdventureSdkSettings : ScriptableObject
    {
        [Header("仅用于指定游戏和发行版本")]
        public string gameId;
        public string distro;

        [Header("冒险专用广告位，留空不启用")]
        public string revivePlacement;
        public string reviveScenario;
        public string doublePlacement;
        public string doubleScenario;

        [Header("单人对局上报，确认服务端协议后启用")]
        public bool sendRoundEnd;
        [Tooltip("必须与 Demo 游戏服务器地址完全一致")]
        public string reportEndpoint;
        [Tooltip("使用与设置页相同的匹配类型 0 或 1")]
        [Range(0, 1)] public int matchType;
    }
}
