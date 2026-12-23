// The visible skin of the room: a textured, bevel-lit surface that appears only when the
// player earns it with a wave, a lamp or a touch. The black screen is still the premise —
// this shader draws nothing at _Reveal 0 — but a revealed wall now has masonry, depth and a
// live cyan edge instead of a flat rectangle.
//
// Four values vary per renderer and are therefore outside the material cbuffer, so a
// MaterialPropertyBlock can drive them:
//   _Reveal  how much of the object has materialised (0..1, a noise dissolve)
//   _Wave    the echo crest that just reached this object (rgb, intensity in a)
//   _Light   the warm light of a nearby placed lantern (rgb, intensity in a)
//   _Pulse   optional always-on breathing for the one light at the exit (intensity)
//
// The bevel is computed from the fractional UV, which means it also works on a Tiled
// SpriteRenderer: every stone in a long wall gets its own top highlight and bottom shadow.
Shader "EchoMaze/RevealedSurface"
{
    Properties
    {
        _MainTex("Surface", 2D) = "white" {}
        // Sprite tooling and SpriteRenderer expect a tint called _Color; without it Unity logs a
        // missing-property error and the renderer can come up untinted.
        _Color("Tint", Color) = (1, 1, 1, 1)
        _EdgeColor("Edge Colour", Color) = (0.40, 0.82, 0.92, 1)
        _TopLight("Top Light", Range(0, 2)) = 0.92
        _BottomShade("Bottom Shade", Range(0, 2)) = 0.52
        _EdgePower("Edge Power", Range(0.4, 8)) = 2.6
        _RevealSoftness("Reveal Softness", Range(0.001, 0.6)) = 0.16
        _Reveal("Reveal", Range(0, 1)) = 0
        _Wave("Wave (rgb x a)", Vector) = (0, 0, 0, 0)
        _Light("Light (rgb x a)", Vector) = (0, 0, 0, 0)
        _Pulse("Pulse", Range(0, 1)) = 0
        // Tiled walls already carry a bevel in their texture. A shader rim on top of a repeated
        // 2 m tile draws a neon grid across the whole wall, so the renderer turns it off.
        _Rim("Rim", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        // One body for every pass. The 2D renderer takes Universal2D; a menu camera or a
        // forward renderer takes UniversalForward. They must never drift apart again.
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        #pragma target 3.0

        sampler2D _MainTex;
        float4 _MainTex_ST;
        float4 _Color;
        float4 _EdgeColor;
        float _TopLight;
        float _BottomShade;
        float _EdgePower;
        float _RevealSoftness;
        float _Reveal;
        float4 _Wave;
        float4 _Light;
        float _Pulse;
        float _Rim;

        struct Attributes
        {
            float4 positionOS : POSITION;
            float4 color      : COLOR;
            float2 uv         : TEXCOORD0;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float4 color      : COLOR;
            float2 uv         : TEXCOORD0;
            float3 positionWS : TEXCOORD1;
        };

        Varyings SurfaceVert(Attributes input)
        {
            Varyings output;
            output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
            output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
            output.uv = input.uv;
            output.color = input.color;
            return output;
        }

        float Hash21(float2 p)
        {
            p = frac(p * float2(123.34, 456.21));
            p += dot(p, p + 45.32);
            return frac(p.x * p.y);
        }

        /// <summary>Smooth value noise, so the reveal grows in patches of wall rather than a
        /// salt-and-pepper of single cells that reads as floating debris at low reveal.</summary>
        float ValueNoise(float2 p)
        {
            float2 i = floor(p);
            float2 f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            float a = Hash21(i);
            float b = Hash21(i + float2(1.0, 0.0));
            float c = Hash21(i + float2(0.0, 1.0));
            float d = Hash21(i + float2(1.0, 1.0));
            return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
        }

        float4 SurfaceFrag(Varyings input) : SV_Target
        {
            float4 tex = tex2D(_MainTex, input.uv) * input.color * _Color;

            // Per-tile bevel. frac() is what keeps a 30 m wall reading as individual blocks
            // instead of one stretched photograph.
            //
            // "rim" has to be a *line*, not a gradient: saturate(1 - edge*2) reaches zero only at
            // the tile centre, so the old version washed half of every tile and a placed lamp
            // turned the masonry into pale slabs. A three-percent border is the width of the
            // mortar joint it is meant to catch.
            float2 f = frac(input.uv);
            float edge = min(min(f.x, 1.0 - f.x), min(f.y, 1.0 - f.y));
            float rim = pow(1.0 - smoothstep(0.0, 0.035, edge), _EdgePower * 0.5) * _Rim;

            // A quiet top-down key light: the top of every block catches a little more.
            float3 col = tex.rgb * lerp(_BottomShade, _TopLight, saturate(f.y));
            col += _EdgeColor.rgb * rim * 0.06;

            // The echo crest. A wash rather than a replacement: the stone has to stay legible
            // while the wave is on it, or the one thing the reveal was for disappears at the moment
            // it arrives. The rim is additive, so the block edge still leads the eye.
            float glow = saturate(_Wave.a);
            col = lerp(col, col * 1.35 + _Wave.rgb * 0.38, glow);
            col += _Wave.rgb * rim * glow * 0.85;

            // Placed-lamp light: warm, broad, and deliberately softer than the wave. The lamp's own
            // halo carries the pool of light; the surface only has to warm up and open its darks.
            float lamp = saturate(_Light.a);
            col = lerp(col, col * 1.35 + _Light.rgb * 0.045, lamp);

            // The exit's one free light. It breathes instead of flashing.
            float pulse = saturate(_Pulse);
            col += _EdgeColor.rgb * rim * pulse * 0.75;

            // Noise dissolve: reveal paints the surface on rather than popping it. The cells are
            // deliberately large (five across a two-metre stone) — a finer hash reads as static,
            // not as masonry coming out of the dark.
            // World space, not UV: a tiled wall would otherwise repeat the same dissolve cell
            // every two metres, and the player would read the pattern instead of the wall.
            float n = ValueNoise(input.positionWS.xy * 0.55) * 0.72 +
                      ValueNoise(input.positionWS.xy * 1.7 + 13.0) * 0.28;
            float mask = saturate((_Reveal - n) / max(0.001, _RevealSoftness));
            mask = smoothstep(0.0, 1.0, mask);
            mask = lerp(mask, 1.0, step(0.999, _Reveal));

            float alpha = tex.a * input.color.a * mask;
            return float4(col, alpha);
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex SurfaceVert
            #pragma fragment SurfaceFrag
            ENDHLSL
        }

        // The menu camera and a forward renderer can both be handed this material. Same body.
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex SurfaceVert
            #pragma fragment SurfaceFrag
            ENDHLSL
        }
    }
}
