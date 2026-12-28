using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// MOCKUPS (Docs/SoldierAnims3D.md): the 3D Soldier's body moves for the abilities that have none yet, two ways to do each (`sdAlt` 1 or 2; 0: as it is
    /// today). A move (SdMove) is a pose for the whole body at each of its times, in the figure's units: the free left hand, the gun in the right hand (from
    /// its shoulder), the chest, the head and the feet. It begins with the cast's callout, as the throws and calls do (SoldierPose3D.cs).
    public partial class ArenaApp
    {
        static int sdAlt = 0;  // which of the two is played (Tools/Preview/soldier.sh, alt=)

        enum SdProp { None, Syringe, Mine, Dart }

        /// A pose on the way: when, the body, the left hand and the way its open palm looks (-1 a fist; 0 up, 1 pushing, 2 down, 3 inward), the gun from the right shoulder.
        struct SdKey
        {
            public float At, Twist, Lean, Crouch, Nod, Look, Tilt, Back, Palm, Yaw, Pitch, On, Feet;
            public Vector3 L, R;
        }

        sealed class SdMove
        {
            public SdKey[] Keys;
            public Vector3 FootL = new Vector3(0.5f, -6.4f, 0f), FootR = new Vector3(-1f, 6.8f, 0f);  // where its feet go, by a key's Feet
            public float HeelR, ToesR;  // the right heel up (kneeling), its toes turned out
            public SdProp Prop;
            public float PropTo;        // it's in its hand until then
            public float Shake;         // trembling with it
            public float Time => Keys[Keys.Length - 1].At;
        }

        static readonly Vector3 SdLow = new Vector3(7f, 1f, -12f);  // the gun hanging in the right hand

        static SdKey Sk(float at, float twist, float lean, float crouch, float nod, float lx, float ly, float lz, float palm = -1f, float feet = 1f, float look = 0f, float tilt = 0f, float back = 0f) => new SdKey
        {
            At = at, Twist = twist, Lean = lean, Crouch = crouch, Nod = nod, L = new Vector3(lx, ly, lz), Palm = palm, Feet = feet, Look = look, Tilt = tilt, Back = back, R = SdLow, Yaw = 0.05f, Pitch = -0.5f,
        };

        /// The same with the gun somewhere else.
        static SdKey Sg(SdKey k, float x, float y, float z, float yaw, float pitch, float on = 0f)
        {
            k.R = new Vector3(x, y, z); k.Yaw = yaw; k.Pitch = pitch; k.On = on;
            return k;
        }

        /// Down on the right knee, the left foot ahead.
        static SdMove SdKneels(params SdKey[] keys) => new SdMove { Keys = keys, FootL = new Vector3(8f, -6f, 0f), FootR = new Vector3(-9.5f, 6f, 0f), HeelR = 1.15f, ToesR = 0.1f };
        static SdMove SdWide(params SdKey[] keys) => new SdMove { Keys = keys, FootL = new Vector3(2.5f, -9.4f, 0f), FootR = new Vector3(-3f, 9.4f, 0f), ToesR = 0.35f };
        static SdMove SdStep(params SdKey[] keys) => new SdMove { Keys = keys, FootL = new Vector3(7.5f, -5.6f, 0f), FootR = new Vector3(-6.5f, 6.6f, 0f), ToesR = 0.5f };

        static SdMove SdRally()
        {
            var keys = new List<SdKey> { Sk(0f, 0f, 0f, 1.5f, 0f, 10f, -9f, 26f), Sk(0.12f, 0.1f, -0.06f, 0f, -0.16f, 3f, -9f, 57f, 1f) };
            for (int i = 1; i <= 8; i++)
            {
                float a = i * MathX.Tau / 4f;
                keys.Add(Sk(0.12f + 0.1f * i, 0.1f + 0.06f * Mathf.Sin(a), -0.06f, 0f, -0.16f, 3f - 1f + Mathf.Cos(a) * 6f, -9f + Mathf.Sin(a) * 7f, 55.5f, 1f));
            }
            keys.Add(Sk(1.15f, 0f, 0f, 0.4f, 0f, 12f, -6f, 24f, -1f, 0f));
            return new SdMove { Keys = keys.ToArray(), FootL = new Vector3(1f, -7.4f, 0f), FootR = new Vector3(-1.5f, 7.8f, 0f), ToesR = 0.3f };
        }

        static SdMove SdSuitUp()
        {
            var keys = new List<SdKey> { Sg(Sk(0f, 0f, 0.05f, 2f, 0.1f, 9f, -14f, 25f), 3f, 7f, -9f, 0.5f, -0.4f) };
            for (int k = 0; k < 6; k++)  // (a plate lands 0.2 s after it sets off, one every 0.08 s: JuggernautLook.cs)
            {
                float at = 0.2f + 0.08f * k, s = k % 2 == 0 ? 1f : -1f;
                keys.Add(Sg(Sk(at, 0.16f * s, -0.12f + 0.05f * s, 1.6f, -0.12f, 1f + s, -24.5f, 25f + s, -1f, 1f, 0f, 0.05f * s), 0f, 14f, -7f, 0.75f, -0.1f));
            }
            keys.Add(Sg(Sk(0.76f, 0f, 0.24f, 6f, 0.05f, 11f, -15f, 17f), 7f, 7f, -11f, 0.35f, -0.2f));
            keys.Add(Sg(Sk(0.95f, 0f, 0.2f, 5f, 0.02f, 11f, -15f, 18f), 7f, 7f, -11f, 0.35f, -0.2f));
            keys.Add(Sk(1.2f, 0.1f, 0.03f, 0.6f, 0f, 12f, -6f, 24f, -1f, 0f));
            return SdWide(keys.ToArray());
        }

        static readonly Dictionary<AbilityId, SdMove[]> SdMoves = new Dictionary<AbilityId, SdMove[]>
        {
            [AbilityId.Barrier] = new[]
            {
                // the fist driven into the floor, on a knee
                SdKneels(Sg(Sk(0f, -0.25f, -0.06f, 0f, -0.05f, 7f, -9f, 50f, -1f, 0.3f), 2f, 5f, -9f, 0.6f, -0.3f), Sg(Sk(0.05f, -0.3f, -0.08f, 0f, -0.05f, 6f, -9f, 52f, -1f, 0.5f), 2f, 5f, -9f, 0.6f, -0.3f),
                    Sg(Sk(0.15f, 0.55f, 0.62f, 9f, 0.1f, 19f, -8f, 3.8f), -2f, 6f, -7f, 0.7f, -0.05f), Sg(Sk(0.48f, 0.55f, 0.58f, 9f, -0.12f, 19f, -8f, 3.8f), -2f, 6f, -7f, 0.7f, -0.05f), Sk(0.82f, 0.2f, 0.03f, 0.8f, 0f, 12f, -6f, 22f, -1f, 0f)),
                // braced behind the forearm
                SdStep(Sk(0f, 0.3f, 0.05f, 2f, 0.1f, 8f, -10f, 30f), Sk(0.08f, 0.85f, 0.2f, 5f, 0.3f, 15f, 1.5f, 33f), Sk(0.16f, 0.8f, 0.05f, 5.6f, 0.34f, 12f, 1.5f, 32f, -1f, 1f, 0f, 0f, 2.6f), Sk(0.3f, 0.85f, 0.2f, 5f, 0.24f, 15f, 1.5f, 33f),
                    Sk(0.62f, 0.85f, 0.2f, 5f, 0.2f, 15f, 1.5f, 33f), Sk(0.9f, 0.2f, 0.03f, 0.6f, 0f, 12f, -6f, 23f, -1f, 0f)),
            },
            [AbilityId.Roar] = new[]
            {
                WithShake(0.35f, SdWide(Sg(Sk(0f, 0f, 0.34f, 4f, 0.3f, 13f, -8f, 24f), 6f, 2f, -9f, 0.1f, -0.4f), Sg(Sk(0.07f, 0f, 0.4f, 4.6f, 0.35f, 13f, -7f, 23f), 6f, 1f, -9f, 0.1f, -0.4f), Sg(Sk(0.2f, 0f, -0.26f, 2.2f, -0.42f, 0f, -26f, 46f), 1f, 15f, 1f, 1f, 0.55f),
                    Sg(Sk(0.8f, 0f, -0.2f, 2.2f, -0.36f, 1f, -27f, 44f), 1f, 15f, 0f, 1f, 0.5f), Sk(1.08f, 0f, 0.03f, 0.6f, 0f, 12f, -6f, 23f, -1f, 0f))),
                SdWide(Sk(0f, -0.1f, 0f, 1f, 0f, 19f, -12f, 33f), Sk(0.09f, 0.2f, -0.12f, 1.4f, -0.14f, 9.6f, -1.5f, 29f), Sk(0.22f, -0.1f, 0f, 0.8f, 0f, 20f, -12f, 33f), Sk(0.31f, 0.2f, -0.12f, 1.4f, -0.14f, 9.6f, -1.5f, 29f),
                    Sk(0.42f, -0.1f, 0f, 0.8f, 0f, 14f, -13f, 34f), Sk(0.56f, 0.7f, 0.24f, 3f, -0.05f, 31f, -6f, 33f), Sk(0.9f, 0.7f, 0.2f, 3f, -0.05f, 31f, -6f, 33f), Sk(1.15f, 0.1f, 0.03f, 0.6f, 0f, 12f, -6f, 23f, -1f, 0f)),
            },
            [AbilityId.Bulldoze] = new[]
            {
                SdStep(Sg(Sk(0f, 1f, 0.5f, 4.5f, 0.12f, 12f, -3f, 24f, -1f, 0f), 11f, -7f, -9f, -1.1f, 0.55f), Sg(Sk(0.05f, 1.15f, 0.62f, 5.5f, 0.1f, 13f, 0f, 22f, -1f, 0f), 11f, -8f, -9f, -1.1f, 0.6f), Sg(Sk(0.36f, 1.15f, 0.62f, 5.5f, 0.1f, 13f, 0f, 22f, -1f, 0f), 11f, -8f, -9f, -1.1f, 0.6f),
                    Sg(Sk(0.46f, 0.7f, -0.2f, 5f, 0.05f, 16f, -17f, 27f, -1f, 1f, 0f, 0f, 3f), 5f, 5f, -11f, 0.3f, -0.2f), Sk(0.8f, 0.2f, 0.03f, 0.8f, 0f, 12f, -6f, 23f, -1f, 0f)),
                SdStep(Sg(Sk(0f, 0f, 0.4f, 4f, -0.1f, 20f, -9f, 24f, -1f, 0f), 13f, 1f, -8f, -1.4f, 0.05f, 1f), Sg(Sk(0.05f, 0f, 0.5f, 5f, -0.2f, 20f, -9f, 24f, -1f, 0f), 19f, 1f, -6f, -1.45f, 0.05f, 1f), Sg(Sk(0.32f, 0f, 0.5f, 5f, -0.2f, 20f, -9f, 24f, -1f, 0f), 19f, 1f, -6f, -1.45f, 0.05f, 1f),
                    Sg(Sk(0.42f, 0f, 0.1f, 5f, 0f, 20f, -9f, 24f, -1f, 1f), 23f, 0f, -2f, -1.45f, 0.15f, 1f), Sg(Sk(0.56f, 0f, -0.08f, 3.5f, 0f, 20f, -9f, 24f, -1f, 1f, 0f, 0f, 2f), 15f, 0f, -9f, -1.3f, 0.2f, 1f), Sg(Sk(0.85f, 0.1f, 0.03f, 0.8f, 0f, 12f, -6f, 23f, -1f, 0f), 9f, -2f, -11f, -1f, 0f, 1f)),
            },
            [AbilityId.Fortress] = new[]
            {
                SdWide(Sk(0f, 0f, 0.2f, 5f, 0.1f, 11f, -8f, 24f, 0f), Sk(0.08f, 0f, 0.24f, 6f, 0.1f, 10f, -8f, 24f, 0f), Sk(0.24f, 0.05f, -0.1f, 1f, -0.4f, 1f, -8.5f, 57f, 0f), Sk(0.32f, 0.05f, -0.06f, 2f, -0.34f, 1f, -8.5f, 55f, 0f),
                    Sk(0.95f, 0.05f, -0.06f, 1.6f, -0.34f, 1f, -8.5f, 55.6f, 0f), Sk(1.25f, 0.1f, 0.03f, 0.6f, 0f, 12f, -6f, 23f, -1f, 0f)),
                // the gun's butt on the floor, the other palm out: halt
                SdWide(Sg(Sk(0f, 0f, -0.05f, 0f, -0.05f, 10f, -10f, 28f), 8f, 1f, 3f, 0.05f, 1.5f), Sg(Sk(0.06f, 0f, -0.06f, 0f, -0.05f, 10f, -10f, 28f), 8f, 1f, 5f, 0.05f, 1.5f), Sg(Sk(0.15f, 0.1f, 0.12f, 3f, 0f, 14f, -10f, 30f, 1f), 9f, 3f, -11.5f, 0.05f, 1.5f),
                    Sg(Sk(0.26f, 0.3f, 0.02f, 1.2f, -0.04f, 27f, -9f, 34f, 1f), 9f, 3f, -14.5f, 0.05f, 1.5f), Sg(Sk(0.95f, 0.3f, 0.02f, 1.2f, -0.04f, 27f, -9f, 34f, 1f), 9f, 3f, -14.5f, 0.05f, 1.5f), Sk(1.25f, 0.1f, 0.03f, 0.6f, 0f, 12f, -6f, 23f, -1f, 0f)),
            },
            [AbilityId.JuggernautSuit] = new[]
            {
                SdSuitUp(),
                WithShake(0.2f, SdWide(Sg(Sk(0f, 0f, 0.4f, 5f, 0.3f, 12f, 1f, 24f), 9f, -9f, -9f, -0.9f, 0.5f), Sg(Sk(0.12f, 0f, 0.6f, 8f, 0.45f, 13f, 2f, 18f), 10f, -10f, -9f, -0.9f, 0.5f), Sg(Sk(0.56f, 0f, 0.62f, 8.4f, 0.5f, 13f, 2f, 17f), 10f, -10f, -9f, -0.9f, 0.5f),
                    Sg(Sk(0.7f, 0f, -0.26f, 1.5f, -0.35f, 0f, -29f, 27f), 1f, 15f, -7f, 0.9f, 0.2f), Sg(Sk(0.98f, 0f, -0.18f, 1.8f, -0.28f, 1f, -28f, 25f), 2f, 14f, -8f, 0.8f, 0.1f), Sk(1.25f, 0f, 0.03f, 0.6f, 0f, 12f, -6f, 23f, -1f, 0f))),
            },
            [AbilityId.MendPulse] = new[]
            {
                // the hand to the heart, then out to them
                SdStep(Sk(0f, -0.05f, 0.06f, 1.4f, 0.16f, 10.5f, -3f, 28f, 3f), Sk(0.12f, -0.1f, 0.12f, 2f, 0.24f, 9.8f, -2.5f, 28f, 3f), Sk(0.24f, 0.45f, 0.04f, 1f, -0.04f, 28f, -10f, 39f, 1f), Sk(0.46f, 0f, -0.1f, 0.8f, -0.12f, 15f, -29f, 41f, 1f),
                    Sk(0.64f, -0.05f, -0.1f, 0.8f, -0.12f, 10f, -31f, 39f, 1f), Sk(0.85f, 0.1f, 0.03f, 0.5f, 0f, 12f, -6f, 24f, -1f, 0f)),
                // a palm held up, pushed twice with the beat
                SdStep(Sk(0f, 0f, 0.02f, 2f, 0f, 9f, -8f, 42f, 0f), Sk(0.09f, 0.05f, -0.06f, 0f, -0.2f, 3f, -8f, 57f, 0f), Sk(0.2f, 0.05f, 0f, 2f, -0.16f, 5f, -8f, 50f, 0f), Sk(0.31f, 0.05f, -0.06f, 0f, -0.24f, 3f, -8f, 57f, 0f),
                    Sk(0.6f, 0.05f, -0.05f, 0.2f, -0.2f, 3f, -8f, 56f, 0f), Sk(0.9f, 0.1f, 0.03f, 0.5f, 0f, 12f, -6f, 24f, -1f, 0f)),
            },
            [AbilityId.Adrenaline] = new[]
            {
                WithProp(SdProp.Syringe, 0.5f, SdStep(Sk(0f, 0f, 0f, 0.6f, 0.1f, 10f, -13f, 33f), Sk(0.08f, -0.1f, 0f, 0.4f, 0.2f, 8f, -15f, 36f), Sk(0.18f, 0.1f, 0.32f, 3f, 0.4f, 8.6f, -7f, 14f), Sk(0.4f, 0.1f, 0.3f, 3f, 0.36f, 8.6f, -7f, 14f),
                    Sk(0.52f, 0f, -0.2f, 0f, -0.3f, 11f, -17f, 21f), Sk(0.68f, 0f, -0.14f, 0.4f, -0.2f, 11f, -16f, 22f), Sk(0.9f, 0.1f, 0.03f, 0.5f, 0f, 12f, -6f, 24f, -1f, 0f))),
                WithProp(SdProp.Syringe, 0.5f, SdStep(Sk(0f, 0f, 0f, 0.6f, 0.05f, 9f, -12f, 33f), Sk(0.12f, 0.15f, 0f, 1f, 0.05f, 4.2f, -8.8f, 37.5f, -1f, 1f, 0.35f, 0.3f), Sk(0.38f, 0.15f, 0.04f, 1.6f, 0.1f, 4.2f, -8.6f, 37f, -1f, 1f, 0.35f, 0.34f),
                    Sk(0.5f, 0f, -0.18f, 0f, -0.25f, 10f, -19f, 27f), Sk(0.66f, 0f, -0.12f, 0.4f, -0.16f, 11f, -17f, 24f), Sk(0.9f, 0.1f, 0.03f, 0.5f, 0f, 12f, -6f, 24f, -1f, 0f))),
            },
            [AbilityId.Lifeline] = new[]
            {
                SdRally(),
                // a palm to the floor, then everyone up with it
                SdKneels(Sk(0f, 0.2f, 0.3f, 5f, 0.2f, 14f, -8f, 16f, 2f, 0.7f), Sk(0.12f, 0.5f, 0.6f, 9f, 0.2f, 15f, -7f, 3f, 2f), Sk(0.36f, 0.5f, 0.6f, 9f, 0.2f, 15f, -7f, 3f, 2f), Sk(0.5f, 0.3f, 0.2f, 6f, -0.1f, 19f, -8f, 24f, 0f, 0.6f),
                    Sk(0.68f, 0.1f, -0.12f, 0f, -0.35f, 6f, -10f, 56f, 0f, 0f), Sk(0.95f, 0.1f, -0.1f, 0f, -0.3f, 6f, -10f, 56f, 0f, 0f), Sk(1.25f, 0.1f, 0.03f, 0.5f, 0f, 12f, -6f, 24f, -1f, 0f)),
            },
            [AbilityId.FieldHospital] = new[]
            {
                // points at it, then waves them in
                SdStep(Sk(0f, 0.3f, 0.04f, 1f, 0f, 20f, -9f, 32f, 1f), Sk(0.1f, 0.6f, 0.1f, 1.6f, -0.04f, 29f, -6f, 35f, 2f), Sk(0.4f, 0.6f, 0.1f, 1.6f, -0.04f, 29f, -6f, 35f, 2f),
                    Sk(0.54f, 0f, 0f, 0.8f, -0.05f, 13f, -20f, 46f, 3f, 1f, -0.5f), Sk(0.68f, 0.35f, 0.08f, 1.2f, 0f, 20f, -4f, 40f, 3f, 1f, -0.35f), Sk(0.84f, 0f, 0f, 0.8f, -0.05f, 13f, -20f, 46f, 3f, 1f, -0.5f), Sk(0.98f, 0.35f, 0.08f, 1.2f, 0f, 20f, -4f, 40f, 3f, 1f, -0.35f),
                    Sk(1.25f, 0.1f, 0.03f, 0.5f, 0f, 12f, -6f, 24f, -1f, 0f)),
                // on the radio
                SdStep(Sk(0f, 0.2f, 0.05f, 1.8f, 0.14f, 2.4f, -8.2f, 41f, -1f, 1f, 0f, -0.16f), Sk(1.1f, 0.2f, 0.05f, 1.8f, 0.14f, 2.4f, -8.2f, 41f, -1f, 1f, 0f, -0.16f), Sk(1.3f, 0.1f, 0.03f, 0.5f, 0f, 12f, -6f, 24f, -1f, 0f)),
            },
            [AbilityId.PoisonDart] = new[]
            {
                // flicked out from across the chest
                WithProp(SdProp.Dart, 0.13f, SdStep(Sk(0f, -0.55f, 0.06f, 2f, 0.05f, 9f, 5f, 33f), Sk(0.05f, -0.65f, 0.06f, 2.4f, 0.05f, 7f, 7f, 34f), Sk(0.15f, 0.45f, 0.18f, 2.6f, 0f, 29f, -9f, 34f, 2f), Sk(0.27f, 0.25f, 0.16f, 2.2f, 0f, 16f, -26f, 30f, 2f),
                    Sk(0.36f, 0.25f, 0.14f, 2f, 0f, 14f, -26f, 28f, 2f), Sk(0.58f, 0.1f, 0.03f, 0.6f, 0f, 12f, -6f, 24f, -1f, 0f))),
                // shot from a launcher on the wrist
                SdStep(Sk(0f, 0.75f, 0.06f, 1.4f, 0.06f, 29f, -7f, 34f), Sk(0.05f, 0.75f, 0.06f, 1.4f, 0.06f, 29.5f, -7f, 34f), Sk(0.1f, 0.6f, -0.08f, 1.8f, 0f, 21f, -8f, 41f, -1f, 1f, 0f, 0f, 1.6f), Sk(0.24f, 0.72f, 0.05f, 1.4f, 0.06f, 28f, -7f, 35f),
                    Sk(0.42f, 0.72f, 0.05f, 1.4f, 0.06f, 28f, -7f, 34f), Sk(0.66f, 0.1f, 0.03f, 0.6f, 0f, 12f, -6f, 24f, -1f, 0f)),
            },
            [AbilityId.Claymore] = new[]
            {
                WithProp(SdProp.Mine, 0.24f, SdKneels(Sk(0f, -0.3f, 0.35f, 5f, 0.12f, 2f, -13f, 11f, 3f, 0.7f), Sk(0.09f, -0.35f, 0.5f, 8.6f, 0.1f, -3f, -13f, 9f, 3f), Sk(0.24f, 0.6f, 0.62f, 9f, 0.02f, 25f, -6f, 4.5f, 2f), Sk(0.44f, 0.6f, 0.6f, 9f, -0.1f, 25f, -6f, 5f, 2f), Sk(0.8f, 0.2f, 0.03f, 0.8f, 0f, 12f, -6f, 22f, -1f, 0f))),
                WithProp(SdProp.Mine, 0.2f, SdStep(Sk(0f, -0.3f, 0.2f, 2.6f, 0.1f, -4f, -13f, 15f, 3f), Sk(0.09f, -0.4f, 0.24f, 3f, 0.1f, -9f, -13f, 17f, 3f), Sk(0.22f, 0.5f, 0.2f, 2.6f, 0f, 25f, -7f, 24f, 0f), Sk(0.34f, 0.5f, 0.06f, 1.4f, -0.04f, 23f, -7f, 38f, 0f), Sk(0.62f, 0.1f, 0.03f, 0.6f, 0f, 12f, -6f, 24f, -1f, 0f))),
            },
            [AbilityId.TacticalVest] = new[]
            {
                // the ripcord across the chest
                SdWide(Sk(0f, -0.3f, 0.08f, 1.6f, 0.12f, 10f, 5f, 32f), Sk(0.07f, -0.35f, 0.1f, 2f, 0.12f, 9.5f, 6f, 32f), Sk(0.19f, 0.5f, -0.16f, 1.6f, -0.1f, 5f, -26f, 18f), Sk(0.42f, 0.45f, -0.12f, 1.4f, -0.08f, 5f, -26f, 18f), Sk(0.7f, 0.1f, 0.03f, 0.6f, 0f, 12f, -6f, 24f, -1f, 0f)),
                // slapped loose, one after another
                SdWide(Sk(0f, -0.1f, 0f, 0.8f, 0.2f, 16f, 2f, 35f, 3f), Sk(0.07f, -0.15f, 0.06f, 1.6f, 0.26f, 10f, 4f, 30f, 3f), Sk(0.16f, 0f, 0f, 0.8f, 0.2f, 17f, -6f, 32f, 3f), Sk(0.24f, 0f, 0.08f, 1.8f, 0.3f, 10f, -3f, 25f, 3f), Sk(0.33f, 0.1f, 0.02f, 0.8f, 0.2f, 15f, -14f, 27f, 3f),
                    Sk(0.41f, 0.1f, 0.12f, 2f, 0.34f, 8f, -9f, 19f, 3f), Sk(0.52f, 0.1f, 0.1f, 1.6f, 0.3f, 9f, -10f, 19f, 3f), Sk(0.78f, 0.1f, 0.03f, 0.6f, 0f, 12f, -6f, 24f, -1f, 0f)),
            },
            [AbilityId.DeployableTurret] = SdDrops(),
            [AbilityId.LiteralTank] = SdDrops(),
        };

        /// Something big falls on it: down under its arm, or guided in and then down.
        static SdMove[] SdDrops() => new[]
        {
            SdKneels(Sg(Sk(0f, 0f, 0.05f, 0.6f, -0.6f, 9f, -9f, 33f), 7f, -2f, -11f, -0.5f, -0.3f), Sg(Sk(0.14f, 0f, 0f, 0.6f, -0.66f, 9f, -9f, 35f, 2f, 0.2f), 7f, -2f, -11f, -0.5f, -0.3f), Sg(Sk(0.3f, 0.1f, 0.42f, 8.6f, 0.3f, 12f, 0f, 41f, 2f), 9f, -8f, -10f, -0.9f, 0.1f),
                Sg(Sk(1.3f, 0.1f, 0.46f, 9f, 0.34f, 12f, 0f, 40f, 2f), 9f, -8f, -10f, -0.9f, 0.1f), Sk(1.6f, 0.1f, 0.03f, 0.6f, 0f, 12f, -6f, 24f, -1f, 0f)),
            SdKneels(Sk(0f, 0f, -0.05f, 0f, -0.5f, 5f, -12f, 50f, 3f, 0f), Sk(0.1f, 0f, -0.08f, 0f, -0.6f, 2f, -13f, 57f, 3f, 0f), Sk(0.19f, 0f, -0.06f, 0.4f, -0.56f, 11f, -11f, 48f, 3f, 0f), Sk(0.28f, 0f, -0.08f, 0f, -0.6f, 2f, -13f, 57f, 3f, 0f), Sk(0.36f, 0f, -0.06f, 0.4f, -0.56f, 11f, -11f, 48f, 3f, 0f),
                Sg(Sk(0.5f, 0.1f, 0.42f, 8.6f, 0.3f, 12f, 0f, 41f, 2f), 9f, -8f, -10f, -0.9f, 0.1f), Sg(Sk(1.3f, 0.1f, 0.46f, 9f, 0.34f, 12f, 0f, 40f, 2f), 9f, -8f, -10f, -0.9f, 0.1f), Sk(1.6f, 0.1f, 0.03f, 0.6f, 0f, 12f, -6f, 24f, -1f, 0f)),
        };

        static SdMove WithShake(float by, SdMove m)
        {
            m.Shake = by;
            return m;
        }

        static SdMove WithProp(SdProp prop, float to, SdMove m)
        {
            m.Prop = prop; m.PropTo = to;
            return m;
        }

        /// The move for `a`; null: none (or as it is today).
        static SdMove SdMoveOf(AbilityId a) => sdAlt > 0 && SdMoves.TryGetValue(a, out var two) ? two[Mathf.Min(sdAlt, two.Length) - 1] : null;

        /// The body `t` s into its move. `firing`: the gun stays up in the right hand (`aimed`), the rest goes round it.
        static SdPose SdMoving(SdMove m, float t, SdPose aimed, WeaponId id, int role, bool firing)
        {
            var ks = m.Keys;
            int i = 1;
            while (i < ks.Length - 1 && t >= ks[i].At)
                i++;
            SdKey a = ks[i - 1], b = ks[i];
            float k = GlSmooth(Mathf.Clamp01((t - a.At) / Mathf.Max(0.001f, b.At - a.At)));
            float shake = m.Shake * (t < m.Time - 0.25f ? 1f : 0f) * Mathf.Sin(t * 74f);
            var q = new SdPose
            {
                Twist = Mathf.Lerp(a.Twist, b.Twist, k) + 0.06f * shake, Lean = Mathf.Lerp(a.Lean, b.Lean, k), Crouch = Mathf.Lerp(a.Crouch, b.Crouch, k), Back = Mathf.Lerp(a.Back, b.Back, k),
                Nod = Mathf.Lerp(a.Nod, b.Nod, k) + 0.1f * shake, Look = Mathf.Lerp(a.Look, b.Look, k), Tilt = Mathf.Lerp(a.Tilt, b.Tilt, k), Bob = 0.8f, Sway = 0.7f,
                L = Vector3.Lerp(a.L, b.L, k) + new Vector3(0f, 0f, shake), Yaw = Mathf.Lerp(a.Yaw, b.Yaw, k), Pitch = Mathf.Lerp(a.Pitch, b.Pitch, k), On = Mathf.Lerp(a.On, b.On, k),
                Feet = Mathf.Lerp(a.Feet, b.Feet, k), Palm = k < 0.5f ? a.Palm : b.Palm,
            };
            if (firing || SdMech(id))
            {
                float low = Mathf.Min(q.Crouch, 4f);
                q.Twist = Mathf.Lerp(aimed.Twist, q.Twist, 0.35f); q.Lean = Mathf.Lerp(aimed.Lean, q.Lean, 0.4f); q.Crouch = Mathf.Lerp(aimed.Crouch, low, 0.5f); q.Nod *= 0.5f; q.Feet = 0f;
                q.R = aimed.R; q.Yaw = aimed.Yaw; q.Pitch = aimed.Pitch; q.On = 0f;
                if (SdStock(id) > 0f)
                {
                    q = SdShouldered(q, id, role, new Vector3(3.4f, -1.4f, -1.2f)); q.On = 0f;
                }
                q.L.z = Mathf.Max(q.L.z, 14f);
                return q;
            }
            q.R = SdShoulder(q, role, 1) + Vector3.Lerp(a.R, b.R, k);
            q.Pitch = Mathf.Max(q.Pitch, -Mathf.Asin(Mathf.Clamp01((q.R.z - 3f) / 38f)));  // (never through the floor)
            return q;
        }

        // --- Hazard Foam's sprayer, solid -------------------------------------------------------------------------------------

        static readonly Vector3 SdWandFore = new Vector3(14f, 0f, 0f);

        /// The sprayer held: 1 from the hip, sweeping; 2 like a fire hose, clamped under the arm, leaning into it.
        static SdPose SdFoaming(bool on, bool run, float t)
        {
            float push = on ? 0.5f + 0.5f * Mathf.Sin(t * 31f) : 0f;
            if (sdAlt == 2)
                return on ? new SdPose { Twist = 0.75f, Lean = 0.3f, Crouch = 4.2f, Back = 1f - 0.4f * push, Nod = 0.02f, R = new Vector3(4f, 10f, 20.5f), Yaw = -0.1f + 0.05f * Mathf.Sin(t * 5f), Pitch = 0.02f, On = 1f, Bob = 0.5f, Feet = 1f }
                    : new SdPose { Twist = 0.3f, Lean = run ? 0.2f : 0.04f, Crouch = 0.8f, R = new Vector3(6f, 11f, 20f), Yaw = -0.5f, Pitch = 0.5f, On = 1f, Bob = 1f, Sway = 1f };
            return on ? new SdPose { Twist = 0.4f, Lean = 0.02f, Crouch = 2f, Back = 0.4f + 0.5f * push, Nod = 0.1f, R = new Vector3(8f, 9.5f, 19f), Yaw = -0.08f + 0.2f * Mathf.Sin(t * 4.4f), Pitch = -0.1f + 0.03f * push, On = 1f, Bob = 0.6f, Feet = 0.6f }
                : new SdPose { Twist = 0.15f, Lean = run ? 0.18f : 0.02f, Crouch = 0.4f, R = new Vector3(9f, 10f, 17f), Yaw = -0.6f, Pitch = -0.45f, On = 1f, Bob = 1f, Sway = 1f };
        }

        /// The canister on its back, the hose round its side and the wand in its hands (figure units), inside the figure's build.
        void SdSprayer(Player p, float t)
        {
            var hips = new Vector3(-sdPose.Back, 0f, 18.5f - sdPose.Crouch);
            float lean = sdPose.Lean * 1.35f, c = Mathf.Cos(sdPose.Twist), s = Mathf.Sin(sdPose.Twist);
            Vector3 up = new Vector3(Mathf.Sin(lean) * c, Mathf.Sin(lean) * s, Mathf.Cos(lean)), fwd = new Vector3(Mathf.Cos(lean) * c, Mathf.Cos(lean) * s, -Mathf.Sin(lean)), side = new Vector3(-s, c, 0f);
            Vector3 tank = hips - fwd * 15f + up * 1f;
            float full = Mathf.Clamp01(p.FoamTank / Game.FoamTankMax);
            msGloss = 0.6f;
            for (int i = 0; i < 6; i++)  // its hazard stripes
                MsLimb(tank + up * (i * 3f), tank + up * (i * 3f + 3f), 5.4f, 5.4f, i % 2 == 0 ? FmYellow : FmInk, 14);
            MsLimb(tank - up * 1.4f, tank, 4.6f, 5.4f, FmHose, 14);
            MsLimb(tank + up * 18f, tank + up * 20f, 5.4f, 3.2f, FmHose, 14);
            MsLimb(tank + up * 20f, tank + up * 22.4f, 1.6f, 1.6f, FmHose, 8);
            MsBox(tank + up * 9f - fwd * 5f, fwd, side, up, new Vector3(0.9f, 1.3f, 6.4f), 0.3f, FmInk);  // the gauge
            if (full > 0.02f)
                MsBox(tank + up * (3.2f + 5.8f * full) - fwd * 5.9f, fwd, side, up, new Vector3(0.3f, 0.8f, 5.8f * full), 0.1f, FmCream);

            Vector3 way = SdWay(sdPose.Yaw, sdPose.Pitch), across = new Vector3(-Mathf.Sin(sdPose.Yaw), Mathf.Cos(sdPose.Yaw), 0f), high = Vector3.Cross(way, across), butt = sdPose.R - way * 6f;
            Vector3 from = tank + up * 21.4f, over = hips + side * 13.5f - fwd * 8f + up * 9f, last = from;
            for (int i = 1; i <= 7; i++)  // the hose
            {
                float k = i / 7f;
                Vector3 at = Vector3.Lerp(Vector3.Lerp(from, over, k), Vector3.Lerp(over, butt, k), k);
                MsLimb(last, at, 1.25f, 1.25f, FmHose, 7);
                last = at;
            }
            MsLimb(butt, sdPose.R + way * 20f, 1.8f, 1.8f, FmYellow, 10);
            MsLimb(sdPose.R + way * 4f, sdPose.R + way * 6f, 2.4f, 2.4f, FmInk, 10);
            MsLimb(sdPose.R + way * 17f, sdPose.R + way * 19.5f, 2.4f, 2.4f, FmInk, 10);
            MsBox(sdPose.R - high * 3f, way, across, high, new Vector3(1.4f, 1.1f, 2.6f), 0.4f, FmInk);
            MsLimb(sdPose.R + way * 20f, sdPose.R + way * 25f, 1.8f, 3.4f, FmHose, 10);
            if (p.Firing && p.FoamTank > 0f)
                for (int i = 0; i < 4; i++)  // the foam at its mouth
                {
                    float k = Mathf.Repeat(t * 9f + i * 0.25f, 1f), r = 1.7f + 2f * k;
                    Vector3 at = sdPose.R + way * (25f + 9f * k) + across * (Mathf.Sin(i * 2.3f + t * 20f) * 1.6f * k) + high * (Mathf.Cos(i * 1.7f + t * 17f) * 1.4f * k);
                    MsBlob(at.x, at.y, at.z, r, r, r, FmCream);
                }
        }

        /// What it has in its left hand for the move it's in.
        void SdHeld(Player p)
        {
            var m = sdMoveNow;
            if (m == null)
                return;
            Vector3 at = sdPose.L;
            if (sdPose.Palm > -0.5f && sdPose.On < 0.5f)  // (an open hand: the model has only a fist)
            {
                Vector3 d = (at - SdShoulder(sdPose, Mathf.Min((int)p.Role, 2), -1)).normalized;
                CmOpen(sdPose.Palm, d, -1, out Vector3 along, out Vector3 back);
                Vector3 side = Vector3.Cross(along, back).normalized;
                Rgba glove = Hx(0x262a22);
                for (int f = 0; f < 4; f++)
                {
                    Vector3 root = at + side * ((f - 1.5f) * 1.35f) + along * 0.8f;
                    MsLimb(root, root + (along + side * ((f - 1.5f) * 0.13f)) * (f == 0 || f == 3 ? 4.6f : 5.5f), 0.95f, 0.66f, glove, 6);
                }
                MsLimb(at - side * 1.6f, at - side * 3.6f + along * 2.4f, 0.95f, 0.7f, glove, 6);
            }
            if (p.Weapon != null && m == SdMoveOf(AbilityId.PoisonDart) && m.Prop == SdProp.None)  // (the launcher on its wrist)
            {
                Vector3 arm = (at - SdShoulder(sdPose, Mathf.Min((int)p.Role, 2), -1)).normalized, up = (Vector3.forward - arm * arm.z).normalized;
                MsBox(at - arm * 6f + up * 3.4f, arm, Vector3.Cross(up, arm), up, new Vector3(4.6f, 1.7f, 1.2f), 0.4f, Hx(0x2a2e28));
                MsLimb(at - arm * 2f + up * 4.4f, at + arm * 2.4f + up * 4.4f, 0.8f, 0.8f, Hx(0x8a9a4a), 7);
                return;
            }
            if (sdMoveT >= m.PropTo)
                return;
            switch (m.Prop)
            {
                case SdProp.Syringe:
                {
                    Vector3 way = sdMoveT < 0.12f ? new Vector3(0.35f, 0f, -0.94f) : m.Keys[2].L.z > 30f ? new Vector3(-0.35f, 0.85f, 0.1f).normalized : new Vector3(-0.25f, 0.1f, -0.96f).normalized;
                    msGloss = 0.9f;
                    MsLimb(at - way * 4f, at + way * 3.4f, 1.5f, 1.5f, Hx(0xff5a62), 9);
                    MsLimb(at + way * 3.4f, at + way * 4.4f, 1.7f, 0.9f, Hx(0xe8ecee), 9);
                    MsLimb(at + way * 4.4f, at + way * 7.6f, 0.34f, 0.2f, Hx(0xe8ecee), 5);
                    MsLimb(at - way * 6.4f, at - way * 4f, 0.7f, 0.7f, Hx(0xe8ecee), 6);
                    MsLimb(at - way * 7f, at - way * 6.2f, 1.9f, 1.9f, Hx(0xe8ecee), 9);
                    break;
                }
                case SdProp.Mine:
                {
                    msGloss = 0.35f;
                    for (int i = -2; i <= 2; i++)
                    {
                        float a = i * 0.26f;
                        Vector3 f = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), side = new Vector3(-f.y, f.x, 0f);
                        MsBox(at + new Vector3(2.6f - 0.35f * i * i, i * 2.4f, -1.2f), f, side, Vector3.forward, new Vector3(0.9f, 1.35f, 2.9f), 0.35f, i % 2 == 0 ? ClayPlate : ClayPlate.Mix(ClayEdge, 0.2f));
                    }
                    MsBlob(at.x + 2.6f, at.y, at.z + 2.4f, 0.7f, 0.7f, 0.7f, Hx(0xff4030));
                    break;
                }
                case SdProp.Dart:
                {
                    Vector3 way = new Vector3(0.94f, -0.3f, 0.1f).normalized;
                    msGloss = 0.8f;
                    MsLimb(at - way * 3f, at + way * 6.4f, 0.55f, 0.2f, Hx(0xdfe6e8), 6);
                    MsLimb(at - way * 5.4f, at - way * 2.6f, 1.5f, 0.6f, Hx(0x6fe04a), 6);
                    break;
                }
            }
        }

        SdMove sdMoveNow;  // the figure being drawn: the move it's in, how far
        float sdMoveT;
    }
}
