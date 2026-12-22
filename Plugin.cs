using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hawks.WoCao
{
    [BepInPlugin("team.aminus.wocao.client", "Hawks's WoCao", "0.1.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        private ConfigEntry<bool> toggle;
        private readonly HashSet<TMP_Text> pending = new HashSet<TMP_Text>();
        private readonly HashSet<TMP_Text> active = new HashSet<TMP_Text>();
        private bool running, rescan;
        private TMP_FontAsset fallback;
        private Font source;

        private sealed class Filter : ITextPreprocessor
        {
            internal readonly ITextPreprocessor Original;
            private readonly TMP_Text label;

            public Filter(TMP_Text label)
            {
                this.label = label;
                Original = label.textPreprocessor;
            }

            public string PreprocessText(string text)
            {
                return Mask.Apply(Original == null ? text : Original.PreprocessText(text), label.richText);
            }
        }

        private void Awake()
        {
            toggle = Config.Bind("General", "Enable WoCao", true,
                "卧槽模式 / Replace visible text with 卧槽. Toggle off to restore the original text.");
            SceneManager.sceneLoaded += OnScene;
        }

        private void OnScene(Scene scene, LoadSceneMode mode) => rescan = true;

        private void OnTextChanged(Object obj)
        {
            if (obj is TMP_Text t && t && !(t.textPreprocessor is Filter)) pending.Add(t);
        }

        private void EnsureFont()
        {
            var fonts = TMP_Settings.fallbackFontAssets;
            if (fonts == null || (fallback && fonts.Contains(fallback))) return;
            foreach (var font in fonts)
                if (font && font.HasCharacter('卧') && font.HasCharacter('槽')) return;
            if (!fallback)
            {
                source = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Noto Sans CJK SC", "Yu Gothic" }, 48);
                if (!source) return;
                fallback = TMP_FontAsset.CreateFontAsset(source);
                if (!fallback) return;
                DontDestroyOnLoad(source);
                DontDestroyOnLoad(fallback);
                fallback.TryAddCharacters("卧槽");
            }
            fonts.Add(fallback);
        }

        private static void Refresh(TMP_Text text)
        {
            text.havePropertiesChanged = true;
            text.SetVerticesDirty();
            text.SetLayoutDirty();
        }

        private void LateUpdate()
        {
            if (!toggle.Value)
            {
                if (running) Restore();
                return;
            }
            if (!running)
            {
                running = rescan = true;
                TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);
            }
            if (rescan)
            {
                rescan = false;
                active.RemoveWhere(t => !t);
                foreach (var t in FindObjectsOfType<TMP_Text>()) OnTextChanged(t);
            }
            if (pending.Count == 0) return;
            if (active.Count > 2048 && Time.frameCount % 300 == 0) active.RemoveWhere(t => !t);
            try { EnsureFont(); }
            catch (System.Exception ex)
            {
                Logger.LogWarning("Could not load a fallback font. Using the game fonts. " + ex.Message);
            }
            foreach (var t in pending)
            {
                if (!t || t.textPreprocessor is Filter || t.GetComponentInParent<TMP_InputField>()) continue;
                t.textPreprocessor = new Filter(t);
                active.Add(t);
                Refresh(t);
            }
            pending.Clear();
        }

        private void Restore()
        {
            running = false;
            TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);
            pending.Clear();
            foreach (var t in active)
            {
                if (!t || !(t.textPreprocessor is Filter filter)) continue;
                t.textPreprocessor = filter.Original;
                Refresh(t);
            }
            active.Clear();
            if (fallback) TMP_Settings.fallbackFontAssets?.Remove(fallback);
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnScene;
            if (running) Restore();
        }
    }
}
