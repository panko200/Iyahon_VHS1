using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Controls;
using YukkuriMovieMaker.Exo;
using YukkuriMovieMaker.Player.Video;
using YukkuriMovieMaker.Plugin.Effects;

namespace Iyahon_VHS1
{
    [VideoEffect("Iyahon_VHS1", ["加工"], ["VHS"])]
    internal class VHSEffect : VideoEffectBase
    {
        public override string Label => "Iyahon_VHS1";

        public enum PresetType
        {
            [Display(Name = "カスタム")]
            Custom,
            [Display(Name = "デフォルト値")]
            Default, [Display(Name = "過剰1")]
            Overkill1, [Display(Name = "過剰2")]
            Overkill2, [Display(Name = "普通1")]
            Ordinary1, [Display(Name = "普通2")]
            Ordinary2, [Display(Name = "抑え目1")]
            Modest1, [Display(Name = "抑え目2")]
            Modest2
        }
        [Display(GroupName = "プリセット", Name = "プリセット", Description = "各種おすすめ設定を適用します。")]
        [EnumComboBox]
        public PresetType PresetGetType
        {
            get => presetGetType;
            set
            {
                if (Set(ref presetGetType, value))
                {
                    ApplyPreset(value);
                }
            }
        }
        private PresetType presetGetType = PresetType.Custom;

        // ===== 1. 解像度劣化 =====
        [Display(GroupName = "解像度劣化", Name = "水平解像度", Description = "水平方向の解像度。下げるとぼやけた画になります。")]
        [AnimationSlider("F0", "%", 10, 100)]
        public Animation HorizontalScale { get; } = new Animation(100, 10, 100); [Display(GroupName = "解像度劣化", Name = "垂直解像度", Description = "垂直方向の解像度。下げるとぼやけた画になります。")]
        [AnimationSlider("F0", "%", 10, 100)]
        public Animation VerticalScale { get; } = new Animation(100, 10, 100); [Display(GroupName = "解像度劣化", Name = "ブラー半径", Description = "縮小後のブラー半径。ジャギーを軽減します。")]
        [AnimationSlider("F1", "px", 0, 20)]
        public Animation BlurRadius { get; } = new Animation(2.0, 0, 20); [Display(GroupName = "解像度劣化", Name = "シャープネス強度", Description = "リンギング(輪郭の白縁)を発生させるシャープネスの強さ。")]
        [AnimationSlider("F1", "", 0, 10)]
        public Animation SharpnessIntensity { get; } = new Animation(3.0, 0, 10); [Display(GroupName = "解像度劣化", Name = "シャープネス幅", Description = "シャープネスの影響範囲(px)。")]
        [AnimationSlider("F1", "px", 0, 5)]
        public Animation SharpnessSize { get; } = new Animation(2.0, 0, 10);

        // ===== 2. 色処理 =====
        [Display(GroupName = "色処理", Name = "減色", Description = "色の階調数。下げるとカラーバンディングが発生します。")][AnimationSlider("F0", "段", 2, 256)]
        public Animation ColorQuantize { get; } = new Animation(256, 2, 256); [Display(GroupName = "色処理", Name = "彩度", Description = "色信号(UV)の強度。100%が元の彩度。")]
        [AnimationSlider("F0", "%", 0, 200)]
        public Animation Saturation { get; } = new Animation(100, 0, 200); [Display(GroupName = "色処理", Name = "色ブラー半径", Description = "色信号(クロマ)の滲み。VHSでは色が横に広がります。")]
        [AnimationSlider("F1", "px", 0, 20)]
        public Animation ChromaBlurRadius { get; } = new Animation(3.0, 0, 20); [Display(GroupName = "色処理", Name = "色ズレ", Description = "色信号の水平オフセット。輝度と色がズレます。")]
        [AnimationSlider("F1", "px", -15, 15)]
        public Animation ChromaShift { get; } = new Animation(3.0, -15, 15); [Display(GroupName = "色処理", Name = "R バランス", Description = "赤チャンネルの強度バランス。")]
        [AnimationSlider("F2", "", 0.8, 1.2)]
        public Animation RBalance { get; } = new Animation(0.95, 0.5, 1.5); [Display(GroupName = "色処理", Name = "G バランス", Description = "緑チャンネルの強度バランス。")]
        [AnimationSlider("F2", "", 0.8, 1.2)]
        public Animation GBalance { get; } = new Animation(1.05, 0.5, 1.5); [Display(GroupName = "色処理", Name = "B バランス", Description = "青チャンネルの強度バランス。")]
        [AnimationSlider("F2", "", 0.8, 1.2)]
        public Animation BBalance { get; } = new Animation(1.00, 0.5, 1.5); [Display(GroupName = "色処理", Name = "カラーバースト異常", Description = "画面左端の特有の色ノイズ(同期異常)のON/OFF。")]
        [ToggleSlider]
        public bool ColorBurstNoise
        {
            get => colorBurstNoise;
            set => Set(ref colorBurstNoise, value);
        }
        private bool colorBurstNoise = true; [Display(GroupName = "色処理", Name = "光のにじみ", Description = "明るい部分や強い色が周囲に溢れ出すハレーション効果。")]
        [AnimationSlider("F1", "%", 0, 100)]
        public Animation Halation { get; } = new Animation(15.0, 0, 100);

        // ===== 3. ノイズ =====
        [Display(GroupName = "ノイズ", Name = "輝度ノイズ", Description = "白黒のザラザラしたノイズ。")][AnimationSlider("F1", "%", 0, 100)]
        public Animation LuminanceNoise { get; } = new Animation(2.0, 0, 100); [Display(GroupName = "ノイズ", Name = "色ノイズ", Description = "カラーのザラザラしたノイズ。")]
        [AnimationSlider("F1", "%", 0, 100)]
        public Animation ChromaNoise { get; } = new Animation(1.0, 0, 100); [Display(GroupName = "ノイズ", Name = "ドロップアウト数", Description = "水平方向の白い傷の発生数。")]
        [AnimationSlider("F0", "個", 0, 50)]
        public Animation DropoutCount { get; } = new Animation(10, 0, 50); [Display(GroupName = "ノイズ", Name = "ドロップアウト長さ", Description = "傷の最大長さ(px)。")]
        [AnimationSlider("F0", "px", 10, 200)]
        public Animation DropoutLength { get; } = new Animation(80, 10, 200); [Display(GroupName = "ノイズ", Name = "ドロップアウト強度", Description = "傷の激しさ(白さ)。")]
        [AnimationSlider("F0", "%", 0, 100)]
        public Animation DropoutIntensity { get; } = new Animation(80, 0, 100);

        // ===== 4. メカニカル =====
        [Display(GroupName = "メカニカル", Name = "ジッター振幅", Description = "横揺れの幅(px)。")][AnimationSlider("F1", "px", 0, 5)]
        public Animation JitterAmplitude { get; } = new Animation(0.5, 0, 10); [Display(GroupName = "メカニカル", Name = "ジッター周波数", Description = "横揺れの波の細かさ。")]
        [AnimationSlider("F3", "", 0.001, 0.20)]
        public Animation JitterFrequency { get; } = new Animation(0.05, 0.001, 0.5); [Display(GroupName = "メカニカル", Name = "ヘッドスイッチング高さ", Description = "画面下部の歪み領域の高さ(%)。")]
        [AnimationSlider("F0", "%", 0, 100)]
        public Animation HeadSwitchHeight { get; } = new Animation(25, 0, 100); [Display(GroupName = "メカニカル", Name = "下部歪み量", Description = "下部の水平方向の歪み量(px)。")]
        [AnimationSlider("F1", "px", 0, 50)]
        public Animation BottomDistortion { get; } = new Animation(15.0, 0, 50); [Display(GroupName = "メカニカル", Name = "トラッキングエラー確率", Description = "同期ズレの発生確率。")]
        [AnimationSlider("F0", "%", 0, 100)]
        public Animation TrackingErrorRate { get; } = new Animation(0, 0, 100); [Display(GroupName = "メカニカル", Name = "走査線", Description = "スキャンラインの表示ON/OFF。")]
        [ToggleSlider]
        public bool Scanlines
        {
            get => scanlines;
            set => Set(ref scanlines, value);
        }
        private bool scanlines = true; [Display(GroupName = "メカニカル", Name = "走査線の明るさ", Description = "走査線の暗線の明るさ。低いほど走査線が目立ちます。")]
        [AnimationSlider("F2", "", 0.5, 1.0)]
        public Animation ScanlineBrightness { get; } = new Animation(0.92, 0.5, 1.0);

        // ===== 5. レベル =====
        [Display(GroupName = "レベル", Name = "黒レベル", Description = "黒潰れのしきい値。この値以下の明るさは黒になります。")][AnimationSlider("F0", "", 0, 50)]
        public Animation BlackLevel { get; } = new Animation(15, 0, 50); [Display(GroupName = "レベル", Name = "白レベル", Description = "白飛びのしきい値。この値以上の明るさは白になります。")]
        [AnimationSlider("F0", "", 200, 255)]
        public Animation WhiteLevel { get; } = new Animation(230, 200, 255);

        // ===== メソッド =====

        public void ApplyPreset(PresetType type)
        {
            switch (type)
            {
                case PresetType.Overkill1:
                    ApplyPresetValue(HorizontalScale, 25);
                    ApplyPresetValue(VerticalScale, 75);
                    ApplyPresetValue(BlurRadius, 4.3);
                    ApplyPresetValue(SharpnessIntensity, 7.1);
                    ApplyPresetValue(SharpnessSize, 7.5);
                    ApplyPresetValue(ColorQuantize, 64);
                    ApplyPresetValue(Saturation, 96);
                    ApplyPresetValue(ChromaBlurRadius, 20);
                    ApplyPresetValue(ChromaShift, 4.5);
                    ApplyPresetValue(RBalance, 0.96);
                    ApplyPresetValue(GBalance, 1.07);
                    ApplyPresetValue(BBalance, 1.00);
                    ColorBurstNoise = true;
                    ApplyPresetValue(Halation, 15.0);
                    ApplyPresetValue(LuminanceNoise, 9.2);
                    ApplyPresetValue(ChromaNoise, 13.5);
                    ApplyPresetValue(DropoutCount, 15);
                    ApplyPresetValue(DropoutLength, 200);
                    ApplyPresetValue(DropoutIntensity, 50);
                    ApplyPresetValue(JitterAmplitude, 5.0);
                    ApplyPresetValue(JitterFrequency, 0.050);
                    ApplyPresetValue(HeadSwitchHeight, 6);
                    ApplyPresetValue(BottomDistortion, 50);
                    ApplyPresetValue(TrackingErrorRate, 0);
                    Scanlines = true;
                    ApplyPresetValue(ScanlineBrightness, 0.92);
                    ApplyPresetValue(BlackLevel, 35);
                    ApplyPresetValue(WhiteLevel, 215);
                    break;
                case PresetType.Overkill2:
                    ApplyPresetValue(HorizontalScale, 50);
                    ApplyPresetValue(VerticalScale, 75);
                    ApplyPresetValue(BlurRadius, 3.2);
                    ApplyPresetValue(SharpnessIntensity, 7.1);
                    ApplyPresetValue(SharpnessSize, 7.5);
                    ApplyPresetValue(ColorQuantize, 64);
                    ApplyPresetValue(Saturation, 96);
                    ApplyPresetValue(ChromaBlurRadius, 20);
                    ApplyPresetValue(ChromaShift, 4.5);
                    ApplyPresetValue(RBalance, 0.96);
                    ApplyPresetValue(GBalance, 1.07);
                    ApplyPresetValue(BBalance, 1.00);
                    ColorBurstNoise = true;
                    ApplyPresetValue(Halation, 15.0);
                    ApplyPresetValue(LuminanceNoise, 9.2);
                    ApplyPresetValue(ChromaNoise, 13.5);
                    ApplyPresetValue(DropoutCount, 15);
                    ApplyPresetValue(DropoutLength, 200);
                    ApplyPresetValue(DropoutIntensity, 50);
                    ApplyPresetValue(JitterAmplitude, 5.0);
                    ApplyPresetValue(JitterFrequency, 0.050);
                    ApplyPresetValue(HeadSwitchHeight, 6);
                    ApplyPresetValue(BottomDistortion, 50);
                    ApplyPresetValue(TrackingErrorRate, 0);
                    Scanlines = true;
                    ApplyPresetValue(ScanlineBrightness, 0.92);
                    ApplyPresetValue(BlackLevel, 15);
                    ApplyPresetValue(WhiteLevel, 235);
                    break;
                case PresetType.Ordinary1:
                    ApplyPresetValue(HorizontalScale, 90);
                    ApplyPresetValue(VerticalScale, 90);
                    ApplyPresetValue(BlurRadius, 2.1);
                    ApplyPresetValue(SharpnessIntensity, 8.4);
                    ApplyPresetValue(SharpnessSize, 2.0);
                    ApplyPresetValue(ColorQuantize, 256);
                    ApplyPresetValue(Saturation, 80);
                    ApplyPresetValue(ChromaBlurRadius, 7.5);
                    ApplyPresetValue(ChromaShift, 2.7);
                    ApplyPresetValue(RBalance, 0.95);
                    ApplyPresetValue(GBalance, 1.05);
                    ApplyPresetValue(BBalance, 1.00);
                    ColorBurstNoise = true;
                    ApplyPresetValue(Halation, 2.0);
                    ApplyPresetValue(LuminanceNoise, 4.4);
                    ApplyPresetValue(ChromaNoise, 11.2);
                    ApplyPresetValue(DropoutCount, 19);
                    ApplyPresetValue(DropoutLength, 200);
                    ApplyPresetValue(DropoutIntensity, 50);
                    ApplyPresetValue(JitterAmplitude, 1.9);
                    ApplyPresetValue(JitterFrequency, 0.020);
                    ApplyPresetValue(HeadSwitchHeight, 4);
                    ApplyPresetValue(BottomDistortion, 15);
                    ApplyPresetValue(TrackingErrorRate, 0);
                    Scanlines = true;
                    ApplyPresetValue(ScanlineBrightness, 0.92);
                    ApplyPresetValue(BlackLevel, 25);
                    ApplyPresetValue(WhiteLevel, 215);
                    break;
                case PresetType.Ordinary2:
                    ApplyPresetValue(HorizontalScale, 95);
                    ApplyPresetValue(VerticalScale, 95);
                    ApplyPresetValue(BlurRadius, 3.6);
                    ApplyPresetValue(SharpnessIntensity, 4.0);
                    ApplyPresetValue(SharpnessSize, 2.0);
                    ApplyPresetValue(ColorQuantize, 256);
                    ApplyPresetValue(Saturation, 80);
                    ApplyPresetValue(ChromaBlurRadius, 7.5);
                    ApplyPresetValue(ChromaShift, 2.7);
                    ApplyPresetValue(RBalance, 0.95);
                    ApplyPresetValue(GBalance, 1.05);
                    ApplyPresetValue(BBalance, 1.00);
                    ColorBurstNoise = true;
                    ApplyPresetValue(Halation, 2.0);
                    ApplyPresetValue(LuminanceNoise, 4.4);
                    ApplyPresetValue(ChromaNoise, 11.2);
                    ApplyPresetValue(DropoutCount, 9);
                    ApplyPresetValue(DropoutLength, 200);
                    ApplyPresetValue(DropoutIntensity, 50);
                    ApplyPresetValue(JitterAmplitude, 1.9);
                    ApplyPresetValue(JitterFrequency, 0.020);
                    ApplyPresetValue(HeadSwitchHeight, 4);
                    ApplyPresetValue(BottomDistortion, 15);
                    ApplyPresetValue(TrackingErrorRate, 0);
                    Scanlines = true;
                    ApplyPresetValue(ScanlineBrightness, 0.92);
                    ApplyPresetValue(BlackLevel, 25);
                    ApplyPresetValue(WhiteLevel, 215);
                    break;
                case PresetType.Modest1:
                    ApplyPresetValue(HorizontalScale, 98);
                    ApplyPresetValue(VerticalScale, 98);
                    ApplyPresetValue(BlurRadius, 2.6);
                    ApplyPresetValue(SharpnessIntensity, 1.9);
                    ApplyPresetValue(SharpnessSize, 2.1);
                    ApplyPresetValue(ColorQuantize, 256);
                    ApplyPresetValue(Saturation, 95);
                    ApplyPresetValue(ChromaBlurRadius, 3.7);
                    ApplyPresetValue(ChromaShift, 1.2);
                    ApplyPresetValue(RBalance, 0.98);
                    ApplyPresetValue(GBalance, 1.03);
                    ApplyPresetValue(BBalance, 1.00);
                    ColorBurstNoise = true;
                    ApplyPresetValue(Halation, 0.0);
                    ApplyPresetValue(LuminanceNoise, 3.2);
                    ApplyPresetValue(ChromaNoise, 8.0);
                    ApplyPresetValue(DropoutCount, 7);
                    ApplyPresetValue(DropoutLength, 125);
                    ApplyPresetValue(DropoutIntensity, 40);
                    ApplyPresetValue(JitterAmplitude, 1.6);
                    ApplyPresetValue(JitterFrequency, 0.020);
                    ApplyPresetValue(HeadSwitchHeight, 4);
                    ApplyPresetValue(BottomDistortion, 10.0);
                    ApplyPresetValue(TrackingErrorRate, 0);
                    Scanlines = true;
                    ApplyPresetValue(ScanlineBrightness, 0.96);
                    ApplyPresetValue(BlackLevel, 15);
                    ApplyPresetValue(WhiteLevel, 235);
                    break;
                case PresetType.Modest2:
                    ApplyPresetValue(HorizontalScale, 98);
                    ApplyPresetValue(VerticalScale, 98);
                    ApplyPresetValue(BlurRadius, 1.7);
                    ApplyPresetValue(SharpnessIntensity, 1.9);
                    ApplyPresetValue(SharpnessSize, 1.3);
                    ApplyPresetValue(ColorQuantize, 256);
                    ApplyPresetValue(Saturation, 95);
                    ApplyPresetValue(ChromaBlurRadius, 3.7);
                    ApplyPresetValue(ChromaShift, 1.2);
                    ApplyPresetValue(RBalance, 0.99);
                    ApplyPresetValue(GBalance, 1.02);
                    ApplyPresetValue(BBalance, 1.01);
                    ColorBurstNoise = true;
                    ApplyPresetValue(Halation, 0.0);
                    ApplyPresetValue(LuminanceNoise, 3.2);
                    ApplyPresetValue(ChromaNoise, 4.0);
                    ApplyPresetValue(DropoutCount, 6);
                    ApplyPresetValue(DropoutLength, 125);
                    ApplyPresetValue(DropoutIntensity, 40);
                    ApplyPresetValue(JitterAmplitude, 1.8);
                    ApplyPresetValue(JitterFrequency, 0.022);
                    ApplyPresetValue(HeadSwitchHeight, 4);
                    ApplyPresetValue(BottomDistortion, 10.0);
                    ApplyPresetValue(TrackingErrorRate, 0);
                    Scanlines = true;
                    ApplyPresetValue(ScanlineBrightness, 0.96);
                    ApplyPresetValue(BlackLevel, 15);
                    ApplyPresetValue(WhiteLevel, 235);
                    break;
                case PresetType.Default:
                    ApplyPresetValue(HorizontalScale, 100);
                    ApplyPresetValue(VerticalScale, 100);
                    ApplyPresetValue(BlurRadius, 2.0);
                    ApplyPresetValue(SharpnessIntensity, 3.0);
                    ApplyPresetValue(SharpnessSize, 2.0);
                    ApplyPresetValue(ColorQuantize, 256);
                    ApplyPresetValue(Saturation, 100);
                    ApplyPresetValue(ChromaBlurRadius, 3.0);
                    ApplyPresetValue(ChromaShift, 3.0);
                    ApplyPresetValue(RBalance, 0.95);
                    ApplyPresetValue(GBalance, 1.05);
                    ApplyPresetValue(BBalance, 1.00);
                    ColorBurstNoise = true;
                    ApplyPresetValue(Halation, 15.0);
                    ApplyPresetValue(LuminanceNoise, 2.0);
                    ApplyPresetValue(ChromaNoise, 1.0);
                    ApplyPresetValue(DropoutCount, 10);
                    ApplyPresetValue(DropoutLength, 80);
                    ApplyPresetValue(DropoutIntensity, 80);
                    ApplyPresetValue(JitterAmplitude, 0.5);
                    ApplyPresetValue(JitterFrequency, 0.05);
                    ApplyPresetValue(HeadSwitchHeight, 25);
                    ApplyPresetValue(BottomDistortion, 15.0);
                    ApplyPresetValue(TrackingErrorRate, 0);
                    Scanlines = true;
                    ApplyPresetValue(ScanlineBrightness, 0.92);
                    ApplyPresetValue(BlackLevel, 17);
                    ApplyPresetValue(WhiteLevel, 244);
                    break;
                case PresetType.Custom:
                default:
                    break;
            }
        }

        static void ApplyPresetValue(Animation anim, double value)
        {
            var clone = new Animation(value, anim.MinValue, anim.MaxValue, anim.Loop);
            if (anim.AnimationType.IsKeyFrameSupported() && anim.KeyFrames != null)
            {
                clone.SetKeyFrames(anim.KeyFrames);
            }
            anim.CopyFrom(clone);
        }

        public override IVideoEffectProcessor CreateVideoEffect(IGraphicsDevicesAndContext devices)
            => new VHSEffectProcessor(devices, this);

        public override IEnumerable<string> CreateExoVideoFilters(int keyFrameIndex, ExoOutputDescription exoOutputDescription)
            => [];

        protected override IEnumerable<IAnimatable> GetAnimatables() => [
            HorizontalScale, VerticalScale, BlurRadius, SharpnessIntensity, SharpnessSize,
            ColorQuantize, Saturation, ChromaBlurRadius, ChromaShift, RBalance, GBalance, BBalance, Halation,
            LuminanceNoise, ChromaNoise, DropoutCount, DropoutLength, DropoutIntensity,
            JitterAmplitude, JitterFrequency, HeadSwitchHeight, BottomDistortion, TrackingErrorRate, ScanlineBrightness,
            BlackLevel, WhiteLevel
        ];
    }
}