using System;
using UnityEngine;

namespace MasaChanStudio
{
    /// <summary>
    /// The usual characters of a 5 x 7 dot matrix display, for code. One number per column, lowest bit on top. A character travels to the
    /// shader as three floats of 14, 14 and 7 bits, which a float holds exactly.
    /// </summary>
    internal static class DotFont
    {
        const string Columns = // from blank (32) to tilde (126), five columns of two hexadecimal digits each
            "0000000000" + "00005F0000" + "0007000700" + "147F147F14" + "242A7F2A12" + "2313086462" + "3649562050" + "0000070000" + // blank ! " # $ % & '
            "001C224100" + "0041221C00" + "14083E0814" + "08083E0808" + "0050300000" + "0808080808" + "0060600000" + "2010080402" + // ( ) * + , - . /
            "3E5149453E" + "00427F4000" + "4261514946" + "2141454B31" + "1814127F10" + "2745454539" + "3C4A494930" + "0171090503" + // 0 - 7
            "3649494936" + "064949291E" + "0036360000" + "0056360000" + "0814224100" + "1414141414" + "0041221408" + "0201510906" + // 8 9 : ; < = > ?
            "324979413E" + "7E1111117E" + "7F49494936" + "3E41414122" + "7F4141221C" + "7F49494941" + "7F09090901" + "3E4149497A" + // @ A - G
            "7F0808087F" + "00417F4100" + "2040413F01" + "7F08142241" + "7F40404040" + "7F020C027F" + "7F0408107F" + "3E4141413E" + // H - O
            "7F09090906" + "3E4151215E" + "7F09192946" + "4649494931" + "01017F0101" + "3F4040403F" + "1F2040201F" + "3F4038403F" + // P - W
            "6314081463" + "0708700807" + "6151494543" + "007F414100" + "0204081020" + "0041417F00" + "0402010204" + "4040404040" + // X Y Z [ \ ] ^ _
            "0001020400" + "2054545478" + "7F48444438" + "3844444420" + "384444487F" + "3854545418" + "087E090102" + "0C5252523E" + // ` a - g
            "7F08040478" + "00447D4000" + "2040443D00" + "7F10284400" + "00417F4000" + "7C04180478" + "7C08040478" + "3844444438" + // h - o
            "7C14141408" + "081414187C" + "7C08040408" + "4854545420" + "043F444020" + "3C4040207C" + "1C2040201C" + "3C4030403C" + // p - w
            "4428102844" + "0C5050503C" + "4464544C44" + "0008364100" + "00007F0000" + "0041360800" + "1008081008";                  // x y z { | } ~

        public static Vector3 Bits(char c)
        {
            int i = c < 32 || c > 126 ? '?' - 32 : c - 32;
            int Column(int k) => Convert.ToInt32(Columns.Substring(i * 10 + k * 2, 2), 16);
            return new Vector3(Column(0) | Column(1) << 7, Column(2) | Column(3) << 7, Column(4));
        }
    }

    /// <summary>A line of code in space, typed character by character, with a cursor.</summary>
    internal sealed class TitleCode
    {
        const int MaxCharacters = 48;

        static readonly int IdCode = Shader.PropertyToID("_Code"), IdState = Shader.PropertyToID("_CodeState"), IdPlace = Shader.PropertyToID("_CodePlace");

        readonly Vector4[] _code = new Vector4[MaxCharacters];
        readonly MaterialPropertyBlock _block = new();
        readonly Vector3 _position;
        readonly float _pitch;
        readonly int _count;
        MeshRenderer _renderer;
        Mesh _mesh;

        /// <param name="position">Middle of the line.</param>
        /// <param name="pitch">Distance from character to character, metres.</param>
        public TitleCode(Transform parent, string text, Material material, Vector3 position, float pitch)
        {
            _position = position;
            _pitch = pitch;
            _count = Mathf.Min(text.Length, MaxCharacters - 1);
            for (int i = 0; i < _count; i++) { var b = DotFont.Bits(text[i]); _code[i] = new Vector4(b.x, b.y, b.z, 0f); }
            _mesh = OpeningMesh.Quads(_count + 1);
            _renderer = OpeningMesh.CreateRenderer(parent, "Code", _mesh, material);
            _renderer.sortingOrder = 21;
        }

        /// <param name="typed">0..1 of the line.</param>
        public void Draw(float typed, float light)
        {
            _renderer.enabled = typed > 0f && light > 0.002f;
            if (!_renderer.enabled) return;
            _block.SetVectorArray(IdCode, _code);
            _block.SetVector(IdState, new Vector4(Mathf.Floor(typed * _count + 1e-3f), _count, light, 0f));
            _block.SetVector(IdPlace, new Vector4(_position.x, _position.y, _position.z, _pitch));
            _renderer.SetPropertyBlock(_block);
        }

        public void Release()
        {
            if (_renderer != null) OpeningMesh.Release(_renderer.gameObject);
            OpeningMesh.Release(_mesh);
            _renderer = null;
            _mesh = null;
        }
    }
}
