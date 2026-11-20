// Mini-carte « à l'encre » : transforme le rendu orthographique de la vraie scène (vue de dessus) en plan dessiné.
// _MainTex : couleur de la scène vue de dessus ; _Walk : zones praticables (NavMesh), en blanc.
// • lavis : la luminosité de la scène est réduite à quelques tons de parchemin, avec un soupçon de sa couleur ;
// • encre : contours (Sobel) des toits et des volumes, et trait plus appuyé au bord des rues ;
// • hachures fines sur le bâti, rues laissées claires.
// Utilisé une seule fois au chargement (Graphics.Blit) : aucun coût par image.
Shader "Hidden/PortesDeTunisie/MinimapInk"
{
    Properties
    {
        _MainTex ("Scene (top view)", 2D) = "white" {}
        _Walk ("Walkable mask", 2D) = "black" {}
        _Paper ("Paper", Color) = (0.93, 0.87, 0.74, 1)
        _Ink ("Ink", Color) = (0.20, 0.13, 0.08, 1)
        _Hatch ("Hatch density", Float) = 260
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex, _Walk;
            float4 _MainTex_TexelSize;
            float4 _Paper, _Ink;
            float _Hatch;

            float Lum(float2 uv) { return dot(tex2D(_MainTex, uv).rgb, float3(0.299, 0.587, 0.114)); }
            float Wk(float2 uv) { return tex2D(_Walk, uv).r; }

            float SobelLum(float2 uv, float2 t)
            {
                float a = Lum(uv + float2(-t.x, -t.y)), b = Lum(uv + float2(0, -t.y)), c = Lum(uv + float2(t.x, -t.y));
                float d = Lum(uv + float2(-t.x, 0)),                                     f = Lum(uv + float2(t.x, 0));
                float g = Lum(uv + float2(-t.x, t.y)),  h = Lum(uv + float2(0, t.y)),  i = Lum(uv + float2(t.x, t.y));
                float gx = -a - 2 * d - g + c + 2 * f + i;
                float gy = -a - 2 * b - c + g + 2 * h + i;
                return length(float2(gx, gy));
            }

            float SobelWalk(float2 uv, float2 t)
            {
                float a = Wk(uv + float2(-t.x, -t.y)), b = Wk(uv + float2(0, -t.y)), c = Wk(uv + float2(t.x, -t.y));
                float d = Wk(uv + float2(-t.x, 0)),                                    f = Wk(uv + float2(t.x, 0));
                float g = Wk(uv + float2(-t.x, t.y)),  h = Wk(uv + float2(0, t.y)),  i = Wk(uv + float2(t.x, t.y));
                float gx = -a - 2 * d - g + c + 2 * f + i;
                float gy = -a - 2 * b - c + g + 2 * h + i;
                return length(float2(gx, gy));
            }

            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 t = _MainTex_TexelSize.xy * 1.25;
                float3 scene = tex2D(_MainTex, i.uv).rgb;
                float l = dot(scene, float3(0.299, 0.587, 0.114));
                float w = saturate(Wk(i.uv));

                // lavis : quelques tons de parchemin + un peu de la couleur réelle (portes bleues, tuiles vertes…)
                float tone = floor(saturate(l * 1.25) * 4.0) / 4.0;
                float3 col = _Paper.rgb * lerp(0.70, 1.0, tone);
                float3 tint = lerp(float3(l, l, l), scene, 0.6);
                col = lerp(col, col * (0.55 + tint), 0.22);

                // bâti : hachures diagonales légères ; rues : papier clair
                float hatch = step(0.78, frac((i.uv.x + i.uv.y) * _Hatch));
                col *= 1.0 - (1.0 - w) * hatch * 0.16;
                col = lerp(col, _Paper.rgb * 1.04, w * 0.6);

                // encre : volumes de la scène (fins), bords des rues (appuyés)
                float e = saturate(SobelLum(i.uv, t) * 2.2 - 0.18) * 0.55;
                float we = saturate(SobelWalk(i.uv, t * 1.2) * 1.4);
                float ink = saturate(max(e * (1.0 - w * 0.5), we));
                col = lerp(col, _Ink.rgb, ink);
                return fixed4(saturate(col), 1);
            }
            ENDCG
        }
    }
}
