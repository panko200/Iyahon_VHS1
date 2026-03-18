using System;
using System.IO;
using System.Numerics;
using System.Runtime.InteropServices;
using Vortice;
using Vortice.Direct2D1;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Player.Video;

namespace Iyahon_VHS1
{
    internal class VHSCustomEffect : D2D1CustomShaderEffectBase
    {
        // --- プロパティ (Processor → Shader) ---
        public float ColorQuantize { set => SetValue((int)Props.ColorQuantize, value); }
        public float Saturation { set => SetValue((int)Props.Saturation, value); }
        public float ChromaBlurRadius { set => SetValue((int)Props.ChromaBlurRadius, value); }
        public float ChromaShift { set => SetValue((int)Props.ChromaShift, value); }

        public float RBalance { set => SetValue((int)Props.RBalance, value); }
        public float GBalance { set => SetValue((int)Props.GBalance, value); }
        public float BBalance { set => SetValue((int)Props.BBalance, value); }
        public float LuminanceNoise { set => SetValue((int)Props.LuminanceNoise, value); }

        public float ChromaNoise { set => SetValue((int)Props.ChromaNoise, value); }
        public float DropoutCount { set => SetValue((int)Props.DropoutCount, value); }
        public float DropoutLength { set => SetValue((int)Props.DropoutLength, value); }
        public float DropoutIntensity { set => SetValue((int)Props.DropoutIntensity, value); }

        public float JitterAmplitude { set => SetValue((int)Props.JitterAmplitude, value); }
        public float JitterFrequency { set => SetValue((int)Props.JitterFrequency, value); }
        public float HeadSwitchHeight { set => SetValue((int)Props.HeadSwitchHeight, value); }
        public float BottomDistortion { set => SetValue((int)Props.BottomDistortion, value); }

        public float TrackingErrorRate { set => SetValue((int)Props.TrackingErrorRate, value); }
        public float Scanlines { set => SetValue((int)Props.Scanlines, value); }
        public float ScanlineBrightness { set => SetValue((int)Props.ScanlineBrightness, value); }
        public float BlackLevel { set => SetValue((int)Props.BlackLevel, value); }

        public float WhiteLevel { set => SetValue((int)Props.WhiteLevel, value); }
        public float FrameNumber { set => SetValue((int)Props.FrameNumber, value); }
        public float TexelWidth { set => SetValue((int)Props.TexelWidth, value); }
        public float TexelHeight { set => SetValue((int)Props.TexelHeight, value); }

        public float BoundsLeft { set => SetValue((int)Props.BoundsLeft, value); }
        public float BoundsTop { set => SetValue((int)Props.BoundsTop, value); }
        public float BoundsRight { set => SetValue((int)Props.BoundsRight, value); }
        public float BoundsBottom { set => SetValue((int)Props.BoundsBottom, value); }

        public float ColorBurstNoise { set => SetValue((int)Props.ColorBurstNoise, value); }
        public float Halation { set => SetValue((int)Props.Halation, value); }

        public VHSCustomEffect(IGraphicsDevicesAndContext devices) : base(Create<EffectImpl>(devices)) { }

        [StructLayout(LayoutKind.Sequential)]
        struct ConstantBuffer
        {
            public float ColorQuantize; public float Saturation; public float ChromaBlurRadius; public float ChromaShift;
            public float RBalance; public float GBalance; public float BBalance; public float LuminanceNoise;
            public float ChromaNoise; public float DropoutCount; public float DropoutLength; public float DropoutIntensity;
            public float JitterAmplitude; public float JitterFrequency; public float HeadSwitchHeight; public float BottomDistortion;
            public float TrackingErrorRate; public float Scanlines; public float ScanlineBrightness; public float BlackLevel;
            public float WhiteLevel; public float FrameNumber; public float TexelWidth; public float TexelHeight;
            public float BoundsLeft; public float BoundsTop; public float BoundsRight; public float BoundsBottom;
            public float ColorBurstNoise; public float Halation; public float Padding1; public float Padding2;
        }

        private enum Props
        {
            ColorQuantize, Saturation, ChromaBlurRadius, ChromaShift,
            RBalance, GBalance, BBalance, LuminanceNoise,
            ChromaNoise, DropoutCount, DropoutLength, DropoutIntensity,
            JitterAmplitude, JitterFrequency, HeadSwitchHeight, BottomDistortion,
            TrackingErrorRate, Scanlines, ScanlineBrightness, BlackLevel,
            WhiteLevel, FrameNumber, TexelWidth, TexelHeight,
            BoundsLeft, BoundsTop, BoundsRight, BoundsBottom,
            ColorBurstNoise, Halation
        }
        [CustomEffect(1)]
        private class EffectImpl : D2D1CustomShaderEffectImplBase<EffectImpl>
        {
            private ConstantBuffer constants;

            protected override void UpdateConstants()
            {
                if (drawInformation is not null)
                {
                    drawInformation.SetPixelShaderConstantBuffer(constants);
                }
            }

            private static byte[] LoadShader()
            {
                var assembly = System.Reflection.Assembly.GetExecutingAssembly();
                using var stream = assembly.GetManifestResourceStream("Iyahon_VHS1.Shaders.VHSShader.cso");
                if (stream is null) throw new FileNotFoundException("Shader resource 'VHSShader.cso' not found.");
                using var ms = new MemoryStream();
                stream.CopyTo(ms);
                return ms.ToArray();
            }

            public override void MapInputRectsToOutputRect(RawRect[] inputRects, RawRect[] inputOpaqueSubRects, out RawRect outputRect, out RawRect outputOpaqueSubRect)
            {
                if (inputRects.Length > 0) outputRect = inputRects[0];
                else outputRect = new RawRect();
                outputOpaqueSubRect = new RawRect();
            }

            public override void MapOutputRectToInputRects(RawRect outputRect, RawRect[] inputRects)
            {
                const int margin = 512;
                if (inputRects.Length > 0)
                {
                    inputRects[0] = new RawRect(
                        outputRect.Left - margin, outputRect.Top - margin,
                        outputRect.Right + margin, outputRect.Bottom + margin
                    );
                }
            }

            public EffectImpl() : base(LoadShader())
            {
                constants = new ConstantBuffer
                {
                    ColorQuantize = 256f,
                    Saturation = 1f,
                    ChromaBlurRadius = 3f,
                    ChromaShift = 3f,
                    RBalance = 0.95f,
                    GBalance = 1.05f,
                    BBalance = 1f,
                    LuminanceNoise = 0.02f,
                    ChromaNoise = 0.01f,
                    DropoutCount = 10f,
                    DropoutLength = 80f,
                    DropoutIntensity = 0.8f,
                    JitterAmplitude = 0.5f,
                    JitterFrequency = 0.05f,
                    HeadSwitchHeight = 0.25f,
                    BottomDistortion = 15f,
                    TrackingErrorRate = 0f,
                    Scanlines = 1f,
                    ScanlineBrightness = 0.92f,
                    BlackLevel = 15f,
                    WhiteLevel = 230f,
                    FrameNumber = 0f,
                    TexelWidth = 1f / 1920f,
                    TexelHeight = 1f / 1080f,
                    BoundsLeft = 0f,
                    BoundsTop = 0f,
                    BoundsRight = 1920f,
                    BoundsBottom = 1080f,
                    ColorBurstNoise = 1f,
                    Halation = 0.15f
                };
            }
            [CustomEffectProperty(PropertyType.Float, (int)Props.ColorQuantize)]
            public float ColorQuantize { get => constants.ColorQuantize; set { constants.ColorQuantize = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, (int)Props.Saturation)]
            public float Saturation { get => constants.Saturation; set { constants.Saturation = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, (int)Props.ChromaBlurRadius)]
            public float ChromaBlurRadius { get => constants.ChromaBlurRadius; set { constants.ChromaBlurRadius = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, (int)Props.ChromaShift)]
            public float ChromaShift { get => constants.ChromaShift; set { constants.ChromaShift = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, (int)Props.RBalance)]
            public float RBalance { get => constants.RBalance; set { constants.RBalance = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, (int)Props.GBalance)]
            public float GBalance { get => constants.GBalance; set { constants.GBalance = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, (int)Props.BBalance)]
            public float BBalance { get => constants.BBalance; set { constants.BBalance = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, (int)Props.LuminanceNoise)]
            public float LuminanceNoise { get => constants.LuminanceNoise; set { constants.LuminanceNoise = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, (int)Props.ChromaNoise)]
            public float ChromaNoise { get => constants.ChromaNoise; set { constants.ChromaNoise = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, (int)Props.DropoutCount)]
            public float DropoutCount { get => constants.DropoutCount; set { constants.DropoutCount = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, (int)Props.DropoutLength)]
            public float DropoutLength { get => constants.DropoutLength; set { constants.DropoutLength = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, (int)Props.DropoutIntensity)]
            public float DropoutIntensity { get => constants.DropoutIntensity; set { constants.DropoutIntensity = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, (int)Props.JitterAmplitude)]
            public float JitterAmplitude { get => constants.JitterAmplitude; set { constants.JitterAmplitude = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, (int)Props.JitterFrequency)]
            public float JitterFrequency { get => constants.JitterFrequency; set { constants.JitterFrequency = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, (int)Props.HeadSwitchHeight)]
            public float HeadSwitchHeight { get => constants.HeadSwitchHeight; set { constants.HeadSwitchHeight = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, (int)Props.BottomDistortion)]
            public float BottomDistortion { get => constants.BottomDistortion; set { constants.BottomDistortion = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, (int)Props.TrackingErrorRate)]
            public float TrackingErrorRate { get => constants.TrackingErrorRate; set { constants.TrackingErrorRate = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, (int)Props.Scanlines)]
            public float Scanlines { get => constants.Scanlines; set { constants.Scanlines = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, (int)Props.ScanlineBrightness)]
            public float ScanlineBrightness { get => constants.ScanlineBrightness; set { constants.ScanlineBrightness = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, (int)Props.BlackLevel)]
            public float BlackLevel { get => constants.BlackLevel; set { constants.BlackLevel = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, (int)Props.WhiteLevel)]
            public float WhiteLevel { get => constants.WhiteLevel; set { constants.WhiteLevel = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, (int)Props.FrameNumber)]
            public float FrameNumber { get => constants.FrameNumber; set { constants.FrameNumber = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, (int)Props.TexelWidth)]
            public float TexelWidth { get => constants.TexelWidth; set { constants.TexelWidth = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, (int)Props.TexelHeight)]
            public float TexelHeight { get => constants.TexelHeight; set { constants.TexelHeight = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, (int)Props.BoundsLeft)]
            public float BoundsLeft { get => constants.BoundsLeft; set { constants.BoundsLeft = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, (int)Props.BoundsTop)]
            public float BoundsTop { get => constants.BoundsTop; set { constants.BoundsTop = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, (int)Props.BoundsRight)]
            public float BoundsRight { get => constants.BoundsRight; set { constants.BoundsRight = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, (int)Props.BoundsBottom)]
            public float BoundsBottom { get => constants.BoundsBottom; set { constants.BoundsBottom = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, (int)Props.ColorBurstNoise)]
            public float ColorBurstNoise { get => constants.ColorBurstNoise; set { constants.ColorBurstNoise = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, (int)Props.Halation)]
            public float Halation { get => constants.Halation; set { constants.Halation = value; UpdateConstants(); } }
        }
    }
}