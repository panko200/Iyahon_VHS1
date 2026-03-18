using System;
using System.Numerics;
using Vortice.Direct2D1;
using Vortice.Direct2D1.Effects;
using Vortice.Mathematics;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Player.Video;

namespace Iyahon_VHS1
{
    internal class VHSEffectProcessor : IVideoEffectProcessor, IDisposable
    {
        private readonly VHSEffect item;
        private readonly IGraphicsDevicesAndContext devices;

        private ID2D1Image? input;

        private Scale? downscaler;
        private GaussianBlur? blurEffect;
        private Scale? upscaler;
        private Crop? postScaleCrop;

        private GaussianBlur? sharpBlur;
        private ID2D1Effect? sharpBlendEffect;
        private Crop? postSharpCrop;

        private Crop? inputCrop;
        private VHSCustomEffect? vhsShaderEffect;

        private ID2D1Image? _lastOutput;
        public ID2D1Image Output => _lastOutput!;

        public VHSEffectProcessor(IGraphicsDevicesAndContext devices, VHSEffect item)
        {
            this.devices = devices;
            this.item = item;
        }

        public void SetInput(ID2D1Image? input)
        {
            this.input = input;
        }

        public void ClearInput()
        {
            this.input = null;
        }

        public DrawDescription Update(EffectDescription effectDescription)
        {
            var dc = devices.DeviceContext;

            if (_lastOutput != null) { _lastOutput.Dispose(); _lastOutput = null; }
            if (this.input == null) return effectDescription.DrawDescription;

            var frame = effectDescription.ItemPosition.Frame;
            var length = effectDescription.ItemDuration.Frame;
            var fps = effectDescription.FPS;

            float horizontalScale = Math.Clamp((float)item.HorizontalScale.GetValue(frame, length, fps) / 100.0f, 0.1f, 1.0f);
            float verticalScale = Math.Clamp((float)item.VerticalScale.GetValue(frame, length, fps) / 100.0f, 0.1f, 1.0f);
            float blurRadius = Math.Clamp((float)item.BlurRadius.GetValue(frame, length, fps), 0f, 20f);
            float sharpnessIntensity = Math.Clamp((float)item.SharpnessIntensity.GetValue(frame, length, fps), 0f, 10f);
            float sharpnessSize = Math.Clamp((float)item.SharpnessSize.GetValue(frame, length, fps), 0f, 10f);

            float colorQuantize = Math.Clamp((float)item.ColorQuantize.GetValue(frame, length, fps), 2f, 256f);
            float saturation = Math.Clamp((float)item.Saturation.GetValue(frame, length, fps) / 100.0f, 0f, 2f);
            float chromaBlurRadius = Math.Clamp((float)item.ChromaBlurRadius.GetValue(frame, length, fps), 0f, 20f);
            float chromaShift = Math.Clamp((float)item.ChromaShift.GetValue(frame, length, fps), -15f, 15f);
            float rBalance = Math.Clamp((float)item.RBalance.GetValue(frame, length, fps), 0.5f, 1.5f);
            float gBalance = Math.Clamp((float)item.GBalance.GetValue(frame, length, fps), 0.5f, 1.5f);
            float bBalance = Math.Clamp((float)item.BBalance.GetValue(frame, length, fps), 0.5f, 1.5f);

            float luminanceNoise = Math.Clamp((float)item.LuminanceNoise.GetValue(frame, length, fps) / 100.0f, 0f, 1f);
            float chromaNoise = Math.Clamp((float)item.ChromaNoise.GetValue(frame, length, fps) / 100.0f, 0f, 1f);
            float dropoutCount = Math.Clamp((float)item.DropoutCount.GetValue(frame, length, fps), 0f, 50f);
            float dropoutLength = Math.Clamp((float)item.DropoutLength.GetValue(frame, length, fps), 10f, 200f);
            float dropoutIntensity = Math.Clamp((float)item.DropoutIntensity.GetValue(frame, length, fps) / 100.0f, 0f, 1f);

            float jitterAmplitude = Math.Clamp((float)item.JitterAmplitude.GetValue(frame, length, fps), 0f, 10f);
            float jitterFrequency = Math.Clamp((float)item.JitterFrequency.GetValue(frame, length, fps), 0.001f, 0.5f);
            float headSwitchHeight = Math.Clamp((float)item.HeadSwitchHeight.GetValue(frame, length, fps) / 100.0f, 0f, 1f);
            float bottomDistortion = Math.Clamp((float)item.BottomDistortion.GetValue(frame, length, fps), 0f, 50f);
            float trackingErrorRate = Math.Clamp((float)item.TrackingErrorRate.GetValue(frame, length, fps) / 100.0f, 0f, 1f);
            bool scanlinesOn = item.Scanlines;
            float scanlineBrightness = Math.Clamp((float)item.ScanlineBrightness.GetValue(frame, length, fps), 0.5f, 1f);

            float blackLevel = Math.Clamp((float)item.BlackLevel.GetValue(frame, length, fps), 0f, 50f);
            float whiteLevel = Math.Clamp((float)item.WhiteLevel.GetValue(frame, length, fps), 200f, 255f);

            bool colorBurstNoise = item.ColorBurstNoise;
            float halation = Math.Clamp((float)item.Halation.GetValue(frame, length, fps) / 100.0f, 0f, 1f);

            var bounds = dc.GetImageLocalBounds(this.input);
            float imgWidth = bounds.Right - bounds.Left;
            float imgHeight = bounds.Bottom - bounds.Top;

            if (float.IsInfinity(bounds.Left) || imgWidth < 1f || imgWidth > 100000f)
            {
                imgWidth = 1920f; imgHeight = 1080f;
                bounds = new Vortice.RawRectF(-imgWidth / 2f, -imgHeight / 2f, imgWidth / 2f, imgHeight / 2f);
            }

            var boundsRect = new Vector4(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom);

            try
            {
                inputCrop ??= new Crop(dc);
                downscaler ??= new Scale(dc);
                blurEffect ??= new GaussianBlur(dc);
                upscaler ??= new Scale(dc);
                postScaleCrop ??= new Crop(dc);
                sharpBlur ??= new GaussianBlur(dc);
                sharpBlendEffect ??= (ID2D1Effect)dc.CreateEffect(EffectGuids.ArithmeticComposite);
                postSharpCrop ??= new Crop(dc);
                vhsShaderEffect ??= new VHSCustomEffect(devices);
            }
            catch
            {
                Dispose();
                return effectDescription.DrawDescription;
            }

            inputCrop.Rectangle = boundsRect;
            inputCrop.SetInput(0, this.input, true);

            ID2D1Image processingImage;
            bool processingImageIsOwned;

            using (var croppedInput = inputCrop.Output)
            {
                bool needResolution = (horizontalScale < 0.99f || verticalScale < 0.99f);
                if (needResolution)
                {
                    downscaler.SetValue((int)ScaleProperties.Scale, new Vector2(horizontalScale, verticalScale));
                    downscaler.SetValue((int)ScaleProperties.InterpolationMode, InterpolationMode.Linear);
                    downscaler.SetInput(0, croppedInput, true);

                    float effectiveBlur = blurRadius > 0.1f ? blurRadius * Math.Min(horizontalScale, verticalScale) : 0.1f;
                    blurEffect.StandardDeviation = effectiveBlur;
                    blurEffect.Optimization = GaussianBlurOptimization.Speed;
                    using (var downOut = downscaler.Output) blurEffect.SetInput(0, downOut, true);

                    upscaler.SetValue((int)ScaleProperties.Scale, new Vector2(1.0f / horizontalScale, 1.0f / verticalScale));
                    upscaler.SetValue((int)ScaleProperties.InterpolationMode, InterpolationMode.NearestNeighbor);
                    using (var blurOut = blurEffect.Output) upscaler.SetInput(0, blurOut, true);

                    postScaleCrop.Rectangle = boundsRect;
                    using (var upOut = upscaler.Output) postScaleCrop.SetInput(0, upOut, true);

                    processingImage = postScaleCrop.Output;
                    processingImageIsOwned = true;
                }
                else
                {
                    processingImage = inputCrop.Output;
                    processingImageIsOwned = true;
                }
            }

            if (sharpnessIntensity > 0.01f && sharpnessSize > 0.01f)
            {
                sharpBlur.StandardDeviation = sharpnessSize;
                sharpBlur.Optimization = GaussianBlurOptimization.Speed;
                sharpBlur.SetInput(0, processingImage, true);

                float amount = sharpnessIntensity;
                var coefficients = new Vector4(0, 1.0f + amount, -amount, 0);
                sharpBlendEffect.SetValue(0, coefficients);

                sharpBlendEffect.SetInput(0, processingImage, true);
                using (var blurredOut = sharpBlur.Output) sharpBlendEffect.SetInput(1, blurredOut, true);

                postSharpCrop.Rectangle = boundsRect;
                using (var sharpOut = sharpBlendEffect.Output) postSharpCrop.SetInput(0, sharpOut!, true);

                if (processingImageIsOwned) processingImage.Dispose();
                processingImage = postSharpCrop.Output;
                processingImageIsOwned = true;
            }

            vhsShaderEffect.SetInput(0, processingImage, true);

            vhsShaderEffect.ColorQuantize = colorQuantize;
            vhsShaderEffect.Saturation = saturation;
            vhsShaderEffect.ChromaBlurRadius = chromaBlurRadius;
            vhsShaderEffect.ChromaShift = chromaShift;
            vhsShaderEffect.RBalance = rBalance;
            vhsShaderEffect.GBalance = gBalance;
            vhsShaderEffect.BBalance = bBalance;
            vhsShaderEffect.LuminanceNoise = luminanceNoise;
            vhsShaderEffect.ChromaNoise = chromaNoise;
            vhsShaderEffect.DropoutCount = dropoutCount;
            vhsShaderEffect.DropoutLength = dropoutLength;
            vhsShaderEffect.DropoutIntensity = dropoutIntensity;
            vhsShaderEffect.JitterAmplitude = jitterAmplitude;
            vhsShaderEffect.JitterFrequency = jitterFrequency;
            vhsShaderEffect.HeadSwitchHeight = headSwitchHeight;
            vhsShaderEffect.BottomDistortion = bottomDistortion;
            vhsShaderEffect.TrackingErrorRate = trackingErrorRate;
            vhsShaderEffect.Scanlines = scanlinesOn ? 1.0f : 0.0f;
            vhsShaderEffect.ScanlineBrightness = scanlineBrightness;
            vhsShaderEffect.BlackLevel = blackLevel;
            vhsShaderEffect.WhiteLevel = whiteLevel;
            vhsShaderEffect.FrameNumber = (float)frame;
            vhsShaderEffect.TexelWidth = 1.0f / imgWidth;
            vhsShaderEffect.TexelHeight = 1.0f / imgHeight;

            vhsShaderEffect.BoundsLeft = bounds.Left;
            vhsShaderEffect.BoundsTop = bounds.Top;
            vhsShaderEffect.BoundsRight = bounds.Right;
            vhsShaderEffect.BoundsBottom = bounds.Bottom;

            vhsShaderEffect.ColorBurstNoise = colorBurstNoise ? 1.0f : 0.0f;
            vhsShaderEffect.Halation = halation;

            _lastOutput = vhsShaderEffect.Output;

            if (processingImageIsOwned) processingImage.Dispose();

            return effectDescription.DrawDescription;
        }

        public void Dispose()
        {
            inputCrop?.SetInput(0, null, true); inputCrop?.Dispose(); inputCrop = null;
            downscaler?.SetInput(0, null, true); downscaler?.Dispose(); downscaler = null;
            blurEffect?.SetInput(0, null, true); blurEffect?.Dispose(); blurEffect = null;
            upscaler?.SetInput(0, null, true); upscaler?.Dispose(); upscaler = null;
            postScaleCrop?.SetInput(0, null, true); postScaleCrop?.Dispose(); postScaleCrop = null;
            sharpBlur?.SetInput(0, null, true); sharpBlur?.Dispose(); sharpBlur = null;
            sharpBlendEffect?.SetInput(0, null, true); sharpBlendEffect?.SetInput(1, null, true);
            sharpBlendEffect?.Dispose(); sharpBlendEffect = null;
            postSharpCrop?.SetInput(0, null, true); postSharpCrop?.Dispose(); postSharpCrop = null;
            vhsShaderEffect?.SetInput(0, null, true); vhsShaderEffect?.Dispose(); vhsShaderEffect = null;
            _lastOutput?.Dispose(); _lastOutput = null;
            this.input = null;
        }
    }
}