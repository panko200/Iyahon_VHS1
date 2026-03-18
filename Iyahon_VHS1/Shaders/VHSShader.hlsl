cbuffer Constants : register(b0)
{
    float colorQuantize;
    float saturation;
    float chromaBlurRadius;
    float chromaShift;

    float rBalance;
    float gBalance;
    float bBalance;
    float luminanceNoise;

    float chromaNoise;
    float dropoutCount;
    float dropoutLength;
    float dropoutIntensity;

    float jitterAmplitude;
    float jitterFrequency;
    float headSwitchHeight;
    float bottomDistortion;

    float trackingErrorRate;
    float scanlines;
    float scanlineBrightness;
    float blackLevel;

    float whiteLevel;
    float frameNumber;
    float texelWidth;
    float texelHeight;

    float boundsLeft;
    float boundsTop;
    float boundsRight;
    float boundsBottom;

    float colorBurstNoise;
    float halation;
    float padding1;
    float padding2;
};

Texture2D<float4> InputTexture : register(t0);
SamplerState InputSampler : register(s0);

// ========================================
// 擬似乱数生成
// ========================================
float hash11(float p)
{
    p = frac(p * 0.1031);
    p *= p + 33.33;
    p *= p + p;
    return frac(p);
}

float hash31(float3 p3)
{
    p3 = frac(p3 * 0.1031);
    p3 += dot(p3, p3.yzx + 31.32);
    return frac((p3.x + p3.y) * p3.z);
}

float signedNoise(float2 uv, float seed)
{
    return hash31(float3(uv * 543.21, seed * 1.7)) * 2.0 - 1.0;
}

// ========================================
// RGB <-> YIQ 変換
// ========================================
float3 RGBtoYIQ(float3 rgb)
{
    return float3(
        dot(rgb, float3(0.299, 0.587, 0.114)),
        dot(rgb, float3(0.596, -0.274, -0.322)),
        dot(rgb, float3(0.212, -0.523, 0.311))
    );
}

float3 YIQtoRGB(float3 yiq)
{
    return float3(
        dot(yiq, float3(1.0, 0.956, 0.621)),
        dot(yiq, float3(1.0, -0.272, -0.647)),
        dot(yiq, float3(1.0, -1.106, 1.703))
    );
}

float3 sampleYIQ(float2 uv)
{
    float4 c = InputTexture.SampleLevel(InputSampler, uv, 0);
    float3 rgb = c.rgb;
    if (c.a > 0.001)
        rgb /= c.a;
    return RGBtoYIQ(rgb);
}

// ========================================
// メインシェーダー
// ========================================
float4 main(float4 pos : SV_POSITION, float4 posScene : SCENE_POSITION, float4 uv0 : TEXCOORD0) : SV_Target
{
    float imgWidth = max(boundsRight - boundsLeft, 1.0);
    float imgHeight = max(boundsBottom - boundsTop, 1.0);

    float2 normalizedUV = float2(
        (posScene.x - boundsLeft) / imgWidth,
        (posScene.y - boundsTop) / imgHeight
    );

    float seed = frameNumber;
    float localTexelWidth = abs(ddx(uv0.x));
    float localTexelHeight = abs(ddy(uv0.y));

    if (localTexelWidth < 1e-6)
        localTexelWidth = texelWidth;
    if (localTexelHeight < 1e-6)
        localTexelHeight = texelHeight;

    float2 currentUV = uv0.xy;

    // --- 1. ジッター (横揺れ) ---
    if (jitterAmplitude > 0.001)
    {
        float lineY = floor(posScene.y);
        float lineJitter = signedNoise(float2(lineY, seed * 1.1), seed * 0.7);
        float waveJitter = sin(posScene.y * jitterFrequency * 6.2831853 + seed * 5.0);
        
        float jitterOffset = (lineJitter * 0.7 + waveJitter * 0.3) * jitterAmplitude;
        currentUV.x += jitterOffset * localTexelWidth;
    }

    // --- 2. トラッキングエラー ---
    if (trackingErrorRate > 0.001)
    {
        if (hash11(seed * 0.137) < trackingErrorRate)
        {
            float baseShift = signedNoise(float2(seed * 0.3, 0.5), seed) * 0.08 * imgWidth;
            float lineShift = signedNoise(float2(posScene.y * 0.05, seed * 0.7), seed) * 0.02 * imgWidth;
            currentUV.x += (baseShift + lineShift) * localTexelWidth;
        }
    }

    // --- 3. ヘッドスイッチング (下部歪み) ---
    float headSwitchFactor = 0.0;
    float headSwitchNoise = 0.0;
    if (headSwitchHeight > 0.001)
    {
        float switchStart = 1.0 - headSwitchHeight;
        if (normalizedUV.y > switchStart)
        {
            float t = (normalizedUV.y - switchStart) / headSwitchHeight;
            headSwitchFactor = t;

            float lineY = floor(posScene.y);
            float lineOffset = signedNoise(float2(lineY * 0.15, seed * 2.0), seed);
            
            float tearProb = t * 0.8;
            float isTear = step(1.0 - tearProb, hash11(lineY * 0.05 + seed * 1.3));
            
            float shiftAmount = isTear * lineOffset * bottomDistortion * t * 3.0;
            float wave = sin(t * 20.0 + seed * 5.0) * bottomDistortion * t * 0.2;
            
            currentUV.x += (shiftAmount + wave) * localTexelWidth;
            headSwitchNoise = hash31(float3(posScene.x * 0.1, lineY, seed));
        }
    }

    // --- 4. テクスチャサンプリング ---
    float4 color = InputTexture.SampleLevel(InputSampler, currentUV, 0);

    float alpha = color.a;
    float3 rgb = color.rgb;
    if (alpha > 0.001)
        rgb /= alpha;

    float3 yiq = RGBtoYIQ(rgb);

    // --- 5 & 6. クロマシフト + クロマブラーの統合 ---
    float2 chromaCenterUV = currentUV + float2(chromaShift * localTexelWidth, 0);

    if (chromaBlurRadius > 0.1)
    {
        float2 chromaAccum = float2(0, 0);
        float totalWeight = 0;

        float sigma = chromaBlurRadius * 0.5;
        float invSigma2 = 1.0 / (2.0 * sigma * sigma);
        int halfSamples = clamp((int) (chromaBlurRadius), 1, 20);

        float chromaStep = max(chromaBlurRadius * 0.5, 1.0);

        for (int i = -halfSamples; i <= halfSamples; i++)
        {
            float offset = (float) i * chromaBlurRadius / (float) halfSamples;
            float sampleX = chromaCenterUV.x + offset * localTexelWidth;
            
            float quantizedX = floor(sampleX / (localTexelWidth * chromaStep)) * (localTexelWidth * chromaStep);
            float quantizedY = floor(chromaCenterUV.y / (localTexelHeight * chromaStep)) * (localTexelHeight * chromaStep);
            float2 sampleUV = float2(quantizedX, quantizedY);

            float w = exp(-(offset * offset) * invSigma2);
            float3 sYiq = sampleYIQ(sampleUV);
            chromaAccum += sYiq.yz * w;
            totalWeight += w;
        }

        if (totalWeight > 0.001)
            yiq.yz = chromaAccum / totalWeight;
    }
    else if (abs(chromaShift) > 0.1)
    {
        float3 shiftedYiq = sampleYIQ(chromaCenterUV);
        yiq.yz = shiftedYiq.yz;
    }

    // --- 7. エッジの色抜け (Chroma Kill) ---
    float yL = sampleYIQ(currentUV - float2(localTexelWidth * 2.0, 0)).x;
    float yR = sampleYIQ(currentUV + float2(localTexelWidth * 2.0, 0)).x;
    float edgeLuma = abs(yR - yL);
    
    float chromaKill = 1.0 - smoothstep(0.1, 0.4, edgeLuma);
    float highLumaKill = 1.0 - smoothstep(0.8, 1.0, yiq.x);
    float totalChromaKill = max(min(chromaKill, highLumaKill), 0.5);

    // --- 8. 左端のカラーバースト異常 ---
    float3 colorBurst = float3(0, 0, 0);
    if (colorBurstNoise > 0.5 && normalizedUV.x < 0.025)
    {
        float edgeDist = normalizedUV.x / 0.025;
        float edgeIntensity = pow(1.0 - edgeDist, 2.0);
        float wave = sin(normalizedUV.y * imgHeight * 0.5 + seed * 10.0);
        
        colorBurst.y = wave * 0.2 * edgeIntensity;
        colorBurst.z = -wave * 0.2 * edgeIntensity;
    }

    // --- 9. 彩度調整 と 色抜けの適用 ---
    yiq.yz *= saturation;
    yiq.yz *= totalChromaKill;
    yiq.yz += colorBurst.yz;

    // --- 10. YIQ -> RGB 変換 ---
    rgb = saturate(YIQtoRGB(yiq));

    // --- 10.5 光のにじみ (Halation) ---
    if (halation > 0.001)
    {
        float3 glow = float3(0, 0, 0);
        float radius = 12.0; // にじみの広がり(px)
        float2 offsets[8] =
        {
            float2(1, 0), float2(-1, 0), float2(0, 1), float2(0, -1),
            float2(0.707, 0.707), float2(-0.707, -0.707), float2(-0.707, 0.707), float2(0.707, -0.707)
        };
        
        for (int i = 0; i < 8; i++)
        {
            float2 sUV = currentUV + offsets[i] * radius * float2(localTexelWidth, localTexelHeight);
            float3 sYiq = sampleYIQ(sUV);
            float3 sRgb = saturate(YIQtoRGB(sYiq));
            
            // 輝度を算出して明るい部分を抽出
            float luma = dot(sRgb, float3(0.299, 0.587, 0.114));
            float extract = smoothstep(0.5, 1.0, luma);
            
            glow += sRgb * extract;
        }
        glow /= 8.0;
        
        // 加算合成で光を溢れさせる
        rgb = saturate(rgb + glow * halation * 2.5);
    }

    // --- 11. 減色処理 ---
    if (colorQuantize < 255.5)
    {
        float steps = max(colorQuantize, 2.0);
        rgb = floor(rgb * (steps - 1.0) + 0.5) / (steps - 1.0);
    }

    // --- 12. ノイズ加算 ---
    if (luminanceNoise > 0.001)
    {
        float n = signedNoise(normalizedUV * float2(imgWidth, imgHeight), seed) * luminanceNoise;
        rgb += n;
    }

    if (chromaNoise > 0.001)
    {
        float nR = signedNoise(normalizedUV * float2(imgWidth, imgHeight) + float2(100.0, 0.0), seed) * chromaNoise;
        float nB = signedNoise(normalizedUV * float2(imgWidth, imgHeight) + float2(0.0, 100.0), seed) * chromaNoise;
        rgb.r += nR;
        rgb.b += nB;
    }

    // --- 13. ドロップアウトノイズ ---
    if (dropoutCount > 0.1 && dropoutIntensity > 0.001)
    {
        float maxDropouts = min(dropoutCount, 50.0);
        for (float d = 0; d < maxDropouts; d += 1.0)
        {
            float dropY = hash31(float3(d * 7.13, seed * 1.31, d * 0.37));
            float dropX = hash31(float3(d * 3.71, seed * 2.17, d * 0.89));
            float dropLen = hash31(float3(d * 5.43, seed * 0.89, d * 1.23)) * dropoutLength / imgWidth;

            float yDist = abs(normalizedUV.y - dropY);
            float lineThickness = 1.5 / imgHeight;
            if (yDist < lineThickness)
            {
                float xStart = dropX;
                float xEnd = dropX + dropLen;
                if (normalizedUV.x >= xStart && normalizedUV.x <= xEnd)
                {
                    float xDist = min(normalizedUV.x - xStart, xEnd - normalizedUV.x);
                    float edgeFade = smoothstep(0.0, 5.0 / imgWidth, xDist);
                    float intensity = dropoutIntensity * (1.0 - smoothstep(0.0, lineThickness, yDist)) * edgeFade;
                    
                    float dropNoise = hash31(float3(posScene.xy, seed));
                    float3 dropColor = float3(0.9, 0.9, 0.9) + dropNoise * 0.1;
                    rgb = lerp(rgb, dropColor, intensity);
                }
            }
        }
    }

    // --- 14. 走査線 ---
    if (scanlines > 0.5)
    {
        float scanlinePos = posScene.y;
        float scanline = abs(fmod(floor(scanlinePos), 2.0));
        float scanFactor = lerp(scanlineBrightness, 1.0, scanline);
        rgb *= scanFactor;
    }

    // --- 15. 黒/白レベルクリッピング ---
    float bLev = blackLevel / 255.0;
    float wLev = whiteLevel / 255.0;
    if (bLev > 0.001 || wLev < 0.999)
    {
        float range = max(wLev - bLev, 0.001);
        rgb = saturate((rgb - bLev) / range);
    }

    // --- 16. RGBバランス ---
    rgb.r *= rBalance;
    rgb.g *= gBalance;
    rgb.b *= bBalance;
    rgb = saturate(rgb);

    // --- 17. ヘッドスイッチング部分の砂嵐 ---
    if (headSwitchFactor > 0.001)
    {
        float noiseT = headSwitchFactor;
        float mixRatio = noiseT * noiseT * 0.6;
        
        float staticNoise = headSwitchNoise;
        rgb = lerp(rgb, float3(staticNoise, staticNoise, staticNoise), mixRatio);
        
        float lineNoise = step(0.95, hash11(floor(posScene.y) * 0.3 + seed));
        rgb += lineNoise * noiseT * 0.5 * float3(1, 1, 1);
    }

    return float4(rgb * alpha, alpha);
}