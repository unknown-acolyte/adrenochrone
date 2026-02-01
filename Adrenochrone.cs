using System;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;
using UnityEngine.UI;
using Logger = BepInEx.Logging.Logger;

namespace Adrenochrone
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public class Adrenochrone : BaseUnityPlugin
    {
        public const string PluginGuid = "com.feadel.adrenochrone.GUID";
        public const string PluginName = "Adrenochrone";
        public const string PluginVersion = "1.0.0";

        public static ConfigEntry<bool> PluginEnabled;

        private static readonly ManualLogSource LOG = BepInEx.Logging.Logger.CreateLogSource(Adrenochrone.PluginName);

        private readonly Harmony _harmony = new Harmony(PluginGuid);


        [UsedImplicitly]
        public void Awake()
        {
            Assembly assembly = Assembly.GetExecutingAssembly();

            _harmony.PatchAll(assembly);

            PluginEnabled = Config.Bind("Enabled", "Plugin Enabled", true, new ConfigDescription("Enable/disable Adrenochrone"));

            PluginEnabled.SettingChanged += (sender, args) => { LOG.LogInfo($"PluginEnabled change to {PluginEnabled.Value}"); };
        }
    }

    [HarmonyPatch]
    public static class Patches
    {
        private const float XSizeAdjustment = -15;

        private static readonly ManualLogSource LOG = Logger.CreateLogSource(Adrenochrone.PluginName);

        private static Transform _rootObjectTransform;
        private static RectTransform _adrenalineBarRootRectTransform;
        private static float _maxAdrenalineDegenTimer;
        private static GameObject _adrenochromeGameObject;
        private static Animator _adrenalineAnimator;
        private static FieldInfo _adrenalineDegenTimerFieldInfo;

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Player), "Awake")]
        public static void PlayerAwakePostfix()
        {
            _adrenalineDegenTimerFieldInfo = AccessTools.Field(typeof(Player), "m_adrenalineDegenTimer");
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Hud), "Awake")]
        public static void HudAwakePostfix()
        {
            if (_rootObjectTransform == null && Hud.instance != null)
            {
                FieldInfo rootObjectFieldInfo = AccessTools.Field(typeof(Hud), "m_rootObject"); // or m_hudRoot
                GameObject rootObjectGameObject = (GameObject)rootObjectFieldInfo.GetValue(Hud.instance);
                _rootObjectTransform = rootObjectGameObject.transform;
            }

            if (_adrenalineBarRootRectTransform == null && Hud.instance != null)
            {
                FieldInfo adrenalineBarRootFieldInfo = AccessTools.Field(typeof(Hud), "m_adrenalineBarRoot");
                _adrenalineBarRootRectTransform = (RectTransform)adrenalineBarRootFieldInfo.GetValue(Hud.instance);
            }

            if (_adrenalineAnimator == null && Hud.instance != null)
            {
                FieldInfo adrenalineAnimatorFieldInfo = AccessTools.Field(typeof(Hud), "m_adrenalineAnimator");
                _adrenalineAnimator = (Animator)adrenalineAnimatorFieldInfo.GetValue(Hud.instance);
            }

            SetupAdrenochromeBar();
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Hud), "LateUpdate")]
        public static void LateUpdatePostfix()
        {
            UpdateAdrenochromeBar();
        }

        private static void SetupAdrenochromeBar()
        {
            if (_adrenochromeGameObject == null && _rootObjectTransform != null && _adrenalineBarRootRectTransform != null)
            {
                _adrenochromeGameObject = new GameObject("AdrenochroneBar");
                _adrenochromeGameObject.transform.SetParent(_rootObjectTransform, false);
                _adrenochromeGameObject.AddComponent<RectTransform>();
                _adrenochromeGameObject.SetActive(false);

                Image image = _adrenochromeGameObject.AddComponent<Image>();
                image.raycastTarget = false;
                image.color = Color.yellow;

                Texture2D texture = new Texture2D(1, 1);
                texture.SetPixel(0, 0, Color.white);
                texture.Apply();
                Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f));
                image.sprite = sprite;
            }
        }

        private static void UpdateAdrenochromeBar()
        {
            if (Adrenochrone.PluginEnabled.Value)
            {
                if (_adrenochromeGameObject != null && _adrenalineBarRootRectTransform != null)
                {
                    bool isAdrenalineBarVisible = _adrenalineAnimator.GetBool("Visible");
                    if (isAdrenalineBarVisible)
                    {
                        float adrenalineDegenTimer = (float)_adrenalineDegenTimerFieldInfo.GetValue(Player.m_localPlayer);
                        _maxAdrenalineDegenTimer = Math.Max(_maxAdrenalineDegenTimer, adrenalineDegenTimer);

                        RectTransform rectTransform = _adrenochromeGameObject.GetComponent<RectTransform>();
                        rectTransform.anchoredPosition = _adrenalineBarRootRectTransform.anchoredPosition;
                        rectTransform.anchorMin = _adrenalineBarRootRectTransform.anchorMin;
                        rectTransform.anchorMax = _adrenalineBarRootRectTransform.anchorMax;
                        rectTransform.pivot = _adrenalineBarRootRectTransform.pivot;
                        rectTransform.sizeDelta =
                            new Vector2(_adrenalineBarRootRectTransform.sizeDelta.x + XSizeAdjustment * adrenalineDegenTimer / _maxAdrenalineDegenTimer, 1);
                    }

                    _adrenochromeGameObject.SetActive(isAdrenalineBarVisible);
                }
                else
                {
                    _adrenochromeGameObject.SetActive(false);
                }
            }
        }
    }
}