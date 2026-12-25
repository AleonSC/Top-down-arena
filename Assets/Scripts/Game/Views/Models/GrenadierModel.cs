using UnityEngine;

namespace Arena
{
    /// The Gas Grenadier in the 3D view: olive drab, a bandolier of gas canisters, a rubber hood with two lit lenses and a hose, modelled, rigged and
    /// animated in Blender (Tools/Blender/GasGrenadier.blend; FigureMesh.cs draws it). Here: which clip it is in and its colours. He tosses his canister
    /// and catches it while he waits; to lob it he draws it back behind his ear, the other arm out at his mark, and throws his whole body after it, then
    /// takes the next from the bandolier as that one lands (GasLobLook.cs has the canister in the air).
    public partial class ArenaApp
    {
        static readonly Vector3 GrenadierFuze = new Vector3(11.66f, 29.06f, 8.42f);  // the top of the canister in his hand, at rest (gas_grenadier.py prints it)
        const float GrenadierStride = 50f;  // the ground a cycle of his walk covers (gas_grenadier.py walk: 2 * half / stance)

        const int LobThings = 52000000;  // (the canisters in the air, past the Devourer's: + whose)

        void MsGrenadier(Enemy e, Rgba col, float t)
        {
            var m = PrisonBlender ? FigureMesh.Get("GasGrenadier") : null;
            if (m == null)
            {
                MsGrenadierSolid(e, col, t);
                return;
            }
            float going = FigureStep(e, out var step), glow = 0f, rate = 18f;
            bool has = true;
            FigurePose(m, "Idle", t * 0.36f + e.Id * 0.37f);
            FigureGait(m, step, GrenadierStride, going);
            if (GasLobOf(e, out float age, out float throwAt, out float flight))
            {
                GasHand(age, throwAt, flight, out _, out _, out _, out has);
                float swing = Mathf.Min(Game.GrenadierSwing, throwAt), tell = throwAt - swing;
                string clip = age < tell ? "Wind" : age < throwAt ? "Throw" : "Reach";
                float at = age < tell ? age / tell : age < throwAt ? (age - tell) / Mathf.Max(0.01f, swing) : (age - throwAt) / Mathf.Max(0.01f, flight);
                FigurePose(m, clip, at, 1f - going);
                FigurePose(m, clip, at, 1f, "spine");
                rate = age < tell ? 30f : 80f;
                glow = age < throwAt ? Mathf.Clamp01(age / Mathf.Max(0.01f, tell)) : 0f;
            }
            FigureEase(step, t, rate);

            Rgba olive = GrenOlive.Mix(MsBoot, 0.15f), can = GasGreen.Mix(GasLobAmber, 0.6f * glow), rubber = new Rgba(0.33f, 0.37f, 0.33f);
            FigurePaint(m);
            msGloss = 0.12f;
            FigureCol(m, "Shirt", olive);
            FigureCol(m, "Trim", olive.Mix(Rgba.White, 0.14f), 1.2f);
            FigureCol(m, "Strap", olive.Mix(MsBoot, 0.4f), 1.6f);
            FigureCol(m, "Slacks", GrenOlive.Mix(MsSlacks, 0.72f));
            FigureCol(m, "Stripe", GrenOlive.Mix(MsSlacks, 0.35f), 1.2f);
            OfficerPaint(m, GasGreen, SecurityHair);
            FigureCol(m, "Leather", MsLeather, 1.4f);
            msGloss = 0.45f;
            FigureCol(m, "Hood", rubber, 0.4f);
            msGloss = 0.6f;
            FigureCol(m, "Gun", MsGun, 1.2f);
            FigureCol(m, "Round", GasGreen.Mix(MsBoot, 0.12f), 2.2f);
            FigureCol(m, "RoundBand", GasGreen.Mix(new Rgba(1f, 1f, 0.85f), 0.6f), 2.6f, false);
            FigureCol(m, "Lens", GasGreen.Mix(GasLobAmber, glow).Mix(Rgba.White, 0.15f), 2f, false);
            if (has)
            {
                msGloss = 0.8f;
                FigureCol(m, "Can", can, 0.4f);
                FigureCol(m, "CanBand", can.Mix(new Rgba(1f, 1f, 0.85f), 0.6f), 0.8f, false);
                FigureCol(m, "Fuze", MsGun, 0.6f);
                FigureCol(m, "Steel", MsSteel, 0.8f);
            }
            FigureDraw(m);
            if (!has)
                return;
            Vector3 top = FigureSpot(m, "can", GrenadierFuze);  // a wisp of gas off its fuze, amber as he's about to throw
            float puff = MathX.Fmod(t * 0.8f + e.Id * 0.37f, 1f), size = 1.6f + puff * 3.6f;
            MsGlow(top.x, top.y, top.z + 1f + puff * 8f, size, size, size, can.WithAlpha(0.45f * (1f - puff)));
            if (glow > 0f)
                MsGlow(top.x, top.y, top.z, 1f + 1.6f * glow, 1f + 1.6f * glow, 1f + 1.6f * glow, GasLobAmber);
        }

        /// His canister on its way (GasLobLook.cs), `z` off the floor over `ground`, `u` of the way there, `far` from his hand to where it lands: tumbling
        /// end over end, gas streaming off it behind. False: not drawn here.
        bool MsFlyingCanister(Enemy e, V2 ground, float face, float z, float u, float far)
        {
            if (!MsThings)
                return false;
            Circle(ground, 5f * (1f - z / 260f), new Rgba(0f, 0f, 0f, 0.4f - z / 400f), 12);  // its shadow
            float unit = e.Radius / MsUnits * 1.25f;
            if (!MsThingBegin(LobThings + e.Id, ground, face, unit, GasLobGreen, 26f, 0, 1f, 0f, z + 5f * unit))
                return true;
            float along = far / unit;
            for (int k = 6; k >= 1; k--)  // where it was just before
            {
                float ut = Mathf.Max(0f, u - k * 0.035f), zt = Mathf.Lerp(GasLobLift, 0f, ut) + GasLobArc * 4f * ut * (1f - ut), size = 2.2f + k * 0.75f;
                MsGlow((ut - u) * along, 0f, (zt - z) / unit, size, size, size, GasLobGreen.WithAlpha(0.4f * (1f - k / 7f)));
            }
            MsPart(V3(0f, 0f, 0f), u * 15f, 0.35f);
            msGloss = 0.8f;
            MsO(0f, -5.4f, 3f, 3f); MsO(0f, -4.8f, 3.6f, 3.6f); MsO(0f, 4.2f, 3.6f, 3.6f); MsO(0f, 5.2f, 2.9f, 2.9f); MsLathe(GasGreen, 14);
            m3Bias = 1.5f;
            MsO(0f, -2f, 3.8f, 3.8f); MsO(0f, 1f, 3.8f, 3.8f); MsLathe(GasGreen.Mix(new Rgba(1f, 1f, 0.85f), 0.6f), 14, 0, 0f, 0f, 0f, false);
            m3Bias = 0f;
            MsLimb(V3(0f, 0f, 5f), V3(0f, 0f, 8.4f), 1.5f, 1.2f, MsGun, 8);
            MsLimb(V3(1.4f, 0f, 8f), V3(4.3f, 0f, 3f), 0.7f, 0.6f, MsGun, 5);
            MsWhole();
            MsThingEnd();
            return true;
        }
    }
}
