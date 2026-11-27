using UnityEngine;

namespace EkibenStation
{
    public enum TravelerAnimState
    {
        WalkingIn,
        Greeting,
        Idle,
        HappyServed,
        Disappointed,
        MissedPanic,
        SprintingOut
    }

    [System.Serializable]
    public class TravelerRig
    {
        public Transform hips;
        public Transform torso;
        public Transform head;
        public Transform leftEye;
        public Transform rightEye;
        public Transform leftBrow;
        public Transform rightBrow;
        public Transform mouth;
        public Transform leftArm;
        public Transform rightArm;
        public Transform leftLeg;
        public Transform rightLeg;
        public Transform carryBentoAnchor;
    }

    public class TravelerAnimator : MonoBehaviour
    {
        public TravelerRig rig;
        public TravelerAnimState state = TravelerAnimState.Idle;
        [Range(0f, 1f)]
        public float urgency = 0f;

        private float stateTimer = 0f;
        private float nodTimer = 0f;
        private float blinkCooldown = 2.5f;
        private float blinkTimer = 0f;
        private float watchCheckCycle = 0f;

        private Vector3 baseHipsPos;
        private Vector3 baseHeadPos;
        private Vector3 baseEyeScaleL = Vector3.one;
        private Vector3 baseEyeScaleR = Vector3.one;
        private Vector3 baseMouthScale = Vector3.one;
        private Vector3 baseBrowPosL;
        private Vector3 baseBrowPosR;

        public void Initialize(TravelerRig travelerRig)
        {
            rig = travelerRig;
            if (rig.hips != null) baseHipsPos = rig.hips.localPosition;
            if (rig.head != null) baseHeadPos = rig.head.localPosition;
            if (rig.leftEye != null) baseEyeScaleL = rig.leftEye.localScale;
            if (rig.rightEye != null) baseEyeScaleR = rig.rightEye.localScale;
            if (rig.mouth != null) baseMouthScale = rig.mouth.localScale;
            if (rig.leftBrow != null) baseBrowPosL = rig.leftBrow.localPosition;
            if (rig.rightBrow != null) baseBrowPosR = rig.rightBrow.localPosition;

            blinkCooldown = Random.Range(2.0f, 4.5f);
        }

        public void SetState(TravelerAnimState newState)
        {
            state = newState;
            stateTimer = 0f;
        }

        public void PlayGreeting()
        {
            SetState(TravelerAnimState.Greeting);
        }

        public void PlayIngredientNod()
        {
            nodTimer = 0.45f;
        }

        public void PlayServedCelebration()
        {
            SetState(TravelerAnimState.HappyServed);
        }

        public void PlayWrongOrderReaction()
        {
            SetState(TravelerAnimState.Disappointed);
        }

        public void PlayMissedTrainShock()
        {
            SetState(TravelerAnimState.MissedPanic);
        }

        private void Update()
        {
            if (rig == null || rig.hips == null) return;

            float dt = Time.deltaTime;
            stateTimer += dt;
            if (nodTimer > 0f) nodTimer = Mathf.Max(0f, nodTimer - dt);

            UpdateBlinking(dt);

            switch (state)
            {
                case TravelerAnimState.WalkingIn:
                    AnimateLocomotion(dt, 9.5f, 32f, 0.025f, 5f);
                    break;
                case TravelerAnimState.Greeting:
                    AnimateGreeting(dt);
                    break;
                case TravelerAnimState.Idle:
                    AnimateIdle(dt);
                    break;
                case TravelerAnimState.HappyServed:
                    AnimateHappyServed(dt);
                    break;
                case TravelerAnimState.Disappointed:
                    AnimateDisappointed(dt);
                    break;
                case TravelerAnimState.MissedPanic:
                    AnimateMissedPanic(dt);
                    break;
                case TravelerAnimState.SprintingOut:
                    AnimateLocomotion(dt, 18f, 54f, 0.045f, 16f);
                    break;
            }
        }

        private void UpdateBlinking(float dt)
        {
            if (rig.leftEye == null || rig.rightEye == null) return;

            blinkCooldown -= dt;
            if (blinkCooldown <= 0f)
            {
                blinkTimer = 0.14f;
                blinkCooldown = urgency > 0.7f ? Random.Range(1.4f, 2.8f) : Random.Range(2.5f, 4.8f);
            }

            float eyeY = 1f;
            if (blinkTimer > 0f)
            {
                blinkTimer -= dt;
                float t = Mathf.Clamp01(blinkTimer / 0.14f);
                eyeY = Mathf.Lerp(1f, 0.12f, Mathf.Sin(t * Mathf.PI));
            }

            rig.leftEye.localScale = new Vector3(baseEyeScaleL.x, baseEyeScaleL.y * eyeY, baseEyeScaleL.z);
            rig.rightEye.localScale = new Vector3(baseEyeScaleR.x, baseEyeScaleR.y * eyeY, baseEyeScaleR.z);
        }

        private void AnimateLocomotion(float dt, float freq, float legSwingDeg, float bounceHeight, float forwardLean)
        {
            float s = Mathf.Sin(Time.time * freq);
            float bounce = Mathf.Abs(s) * bounceHeight;

            rig.hips.localPosition = Vector3.Lerp(rig.hips.localPosition, baseHipsPos + new Vector3(0f, bounce, 0f), dt * 16f);
            rig.torso.localRotation = Quaternion.Slerp(rig.torso.localRotation, Quaternion.Euler(forwardLean, s * 4f, 0f), dt * 12f);
            rig.head.localRotation = Quaternion.Slerp(rig.head.localRotation, Quaternion.Euler(-forwardLean * 0.4f, 0f, 0f), dt * 10f);

            if (rig.leftLeg != null) rig.leftLeg.localRotation = Quaternion.Euler(s * legSwingDeg, 0f, 0f);
            if (rig.rightLeg != null) rig.rightLeg.localRotation = Quaternion.Euler(-s * legSwingDeg, 0f, 0f);

            if (state == TravelerAnimState.SprintingOut)
            {
                if (rig.leftArm != null) rig.leftArm.localRotation = Quaternion.Euler(-s * legSwingDeg * 0.9f - 25f, 0f, -8f);
                if (rig.rightArm != null) rig.rightArm.localRotation = Quaternion.Euler(s * legSwingDeg * 0.9f - 25f, 0f, 8f);
            }
            else
            {
                if (rig.leftArm != null) rig.leftArm.localRotation = Quaternion.Euler(-s * legSwingDeg * 0.65f, 0f, -5f);
                if (rig.rightArm != null) rig.rightArm.localRotation = Quaternion.Euler(s * legSwingDeg * 0.65f, 0f, 5f);
            }

            UpdateFacialExpression(false, urgency > 0.7f);
        }

        private void AnimateGreeting(float dt)
        {
            float t = Mathf.Clamp01(stateTimer / 0.85f);
            float nod = Mathf.Sin(t * Mathf.PI * 2f) * 14f;
            float waveAngle = Mathf.Sin(t * Mathf.PI * 4f) * 18f;
            float lift = Mathf.Sin(t * Mathf.PI);

            rig.hips.localPosition = Vector3.Lerp(rig.hips.localPosition, baseHipsPos + new Vector3(0f, lift * 0.015f, 0f), dt * 12f);
            rig.torso.localRotation = Quaternion.Slerp(rig.torso.localRotation, Quaternion.Euler(Mathf.Max(0f, nod * 0.5f), 0f, 0f), dt * 12f);
            rig.head.localRotation = Quaternion.Slerp(rig.head.localRotation, Quaternion.Euler(nod, -6f, 0f), dt * 14f);

            // Right arm waves cheerfully at vendor
            if (rig.rightArm != null)
                rig.rightArm.localRotation = Quaternion.Slerp(rig.rightArm.localRotation, Quaternion.Euler(-120f * lift, 0f, (26f + waveAngle) * lift + 4f), dt * 14f);
            if (rig.leftArm != null)
                rig.leftArm.localRotation = Quaternion.Slerp(rig.leftArm.localRotation, Quaternion.Euler(-6f, 0f, -5f), dt * 10f);

            if (rig.leftLeg != null) rig.leftLeg.localRotation = Quaternion.Slerp(rig.leftLeg.localRotation, Quaternion.identity, dt * 12f);
            if (rig.rightLeg != null) rig.rightLeg.localRotation = Quaternion.Slerp(rig.rightLeg.localRotation, Quaternion.identity, dt * 12f);

            UpdateFacialExpression(true, false);

            if (stateTimer >= 0.85f)
            {
                SetState(TravelerAnimState.Idle);
            }
        }

        private void AnimateIdle(float dt)
        {
            float breatheSpeed = Mathf.Lerp(2.0f, 4.5f, urgency);
            float breathe = Mathf.Sin(Time.time * breatheSpeed);
            float sway = Mathf.Sin(Time.time * Mathf.Lerp(1.2f, 2.8f, urgency));

            // Anxious toe-tap bounce when train departure is urgent
            float tapBounce = urgency >= 0.75f ? Mathf.Abs(Mathf.Sin(Time.time * 7.5f)) * 0.008f : 0f;
            rig.hips.localPosition = Vector3.Lerp(rig.hips.localPosition, baseHipsPos + new Vector3(sway * 0.01f, breathe * 0.008f + tapBounce, 0f), dt * 10f);

            // Wrist-watch check & glancing toward train behind them as urgency climbs
            watchCheckCycle += dt;
            bool checkingWatch = false;
            bool glancingTrain = false;

            if (urgency >= 0.45f)
            {
                float period = urgency >= 0.75f ? 3.4f : 5.2f;
                float phase = Mathf.Repeat(watchCheckCycle, period);
                checkingWatch = phase > 1.0f && phase < 2.1f;
                glancingTrain = phase >= 2.2f && phase < 3.2f;
            }

            float torsoPitch = 2f + breathe * 1.5f;
            float torsoYaw = glancingTrain ? -16f : sway * 2f;
            rig.torso.localRotation = Quaternion.Slerp(rig.torso.localRotation, Quaternion.Euler(torsoPitch, torsoYaw, 0f), dt * 7f);

            // Head looks down slightly at bento, nods on ingredient, or turns back toward train
            float nodPitch = nodTimer > 0f ? Mathf.Sin((nodTimer / 0.45f) * Mathf.PI) * 18f : 0f;
            float headPitch = glancingTrain ? -4f : (checkingWatch ? 18f : 7f + nodPitch + breathe * 1.8f);
            float headYaw = glancingTrain ? -48f : (checkingWatch ? -14f : 12f + sway * 4f);
            float headRoll = nodTimer > 0f ? 4f : sway * 2f;
            rig.head.localRotation = Quaternion.Slerp(rig.head.localRotation, Quaternion.Euler(headPitch, headYaw, headRoll), dt * 8f);

            // Left arm lifts to check wristwatch when hurrying
            Quaternion targetLeftArm = checkingWatch
                ? Quaternion.Euler(-68f, 24f, -18f)
                : Quaternion.Euler(-8f + breathe * 2f, 0f, -5f);
            Quaternion targetRightArm = Quaternion.Euler(-8f - breathe * 2f, 0f, 5f);

            if (rig.leftArm != null) rig.leftArm.localRotation = Quaternion.Slerp(rig.leftArm.localRotation, targetLeftArm, dt * 8f);
            if (rig.rightArm != null) rig.rightArm.localRotation = Quaternion.Slerp(rig.rightArm.localRotation, targetRightArm, dt * 8f);

            // Legs settle cleanly (subtle right-foot tap when urgent)
            float tapAngle = urgency >= 0.75f ? Mathf.Sin(Time.time * 15f) * 4f : 0f;
            if (rig.leftLeg != null) rig.leftLeg.localRotation = Quaternion.Slerp(rig.leftLeg.localRotation, Quaternion.identity, dt * 10f);
            if (rig.rightLeg != null) rig.rightLeg.localRotation = Quaternion.Slerp(rig.rightLeg.localRotation, Quaternion.Euler(tapAngle, 0f, 0f), dt * 10f);

            UpdateFacialExpression(nodTimer > 0f, urgency >= 0.7f);
        }

        private void AnimateHappyServed(float dt)
        {
            // Joyful mini hop followed by deep grateful Japanese bow (ojigi) holding the bento
            float hop = stateTimer < 0.28f ? Mathf.Sin((stateTimer / 0.28f) * Mathf.PI) * 0.045f : 0f;
            float bowCurve = stateTimer > 0.18f ? Mathf.Sin(Mathf.Clamp01((stateTimer - 0.18f) / 0.65f) * Mathf.PI) : 0f;

            rig.hips.localPosition = Vector3.Lerp(rig.hips.localPosition, baseHipsPos + new Vector3(0f, hop, 0f), dt * 16f);
            rig.torso.localRotation = Quaternion.Slerp(rig.torso.localRotation, Quaternion.Euler(bowCurve * 26f, 0f, 0f), dt * 12f);
            rig.head.localRotation = Quaternion.Slerp(rig.head.localRotation, Quaternion.Euler(bowCurve * 16f, 0f, 0f), dt * 12f);

            // Both arms hold the bento politely in front of chest
            if (rig.leftArm != null) rig.leftArm.localRotation = Quaternion.Slerp(rig.leftArm.localRotation, Quaternion.Euler(-52f, 22f, 8f), dt * 14f);
            if (rig.rightArm != null) rig.rightArm.localRotation = Quaternion.Slerp(rig.rightArm.localRotation, Quaternion.Euler(-52f, -22f, -8f), dt * 14f);

            UpdateFacialExpression(true, false);
        }

        private void AnimateDisappointed(float dt)
        {
            float shake = Mathf.Sin(stateTimer * 18f) * 18f * Mathf.Clamp01(1f - stateTimer / 0.7f);
            rig.hips.localPosition = Vector3.Lerp(rig.hips.localPosition, baseHipsPos + new Vector3(0f, -0.02f, 0f), dt * 10f);
            rig.torso.localRotation = Quaternion.Slerp(rig.torso.localRotation, Quaternion.Euler(10f, 0f, 0f), dt * 10f);
            rig.head.localRotation = Quaternion.Slerp(rig.head.localRotation, Quaternion.Euler(16f, shake, 6f), dt * 14f);

            if (rig.leftArm != null) rig.leftArm.localRotation = Quaternion.Slerp(rig.leftArm.localRotation, Quaternion.Euler(4f, 0f, -6f), dt * 10f);
            if (rig.rightArm != null) rig.rightArm.localRotation = Quaternion.Slerp(rig.rightArm.localRotation, Quaternion.Euler(4f, 0f, 6f), dt * 10f);

            UpdateFacialExpression(false, true);
        }

        private void AnimateMissedPanic(float dt)
        {
            float jump = Mathf.Sin(Mathf.Clamp01(stateTimer / 0.35f) * Mathf.PI) * 0.06f;
            rig.hips.localPosition = Vector3.Lerp(rig.hips.localPosition, baseHipsPos + new Vector3(0f, jump, 0f), dt * 18f);
            rig.torso.localRotation = Quaternion.Slerp(rig.torso.localRotation, Quaternion.Euler(-8f, -20f, 0f), dt * 14f);
            rig.head.localRotation = Quaternion.Slerp(rig.head.localRotation, Quaternion.Euler(-10f, -25f, 0f), dt * 14f);

            // Startled arms thrown up!
            if (rig.leftArm != null) rig.leftArm.localRotation = Quaternion.Slerp(rig.leftArm.localRotation, Quaternion.Euler(-135f, 0f, -24f), dt * 16f);
            if (rig.rightArm != null) rig.rightArm.localRotation = Quaternion.Slerp(rig.rightArm.localRotation, Quaternion.Euler(-135f, 0f, 24f), dt * 16f);

            UpdateFacialExpression(false, true);
        }

        private void UpdateFacialExpression(bool happy, bool worried)
        {
            if (rig.leftBrow != null && rig.rightBrow != null)
            {
                if (worried)
                {
                    rig.leftBrow.localRotation = Quaternion.Euler(0f, 0f, -18f);
                    rig.rightBrow.localRotation = Quaternion.Euler(0f, 0f, 18f);
                    rig.leftBrow.localPosition = baseBrowPosL + new Vector3(0f, 0.012f, 0f);
                    rig.rightBrow.localPosition = baseBrowPosR + new Vector3(0f, 0.012f, 0f);
                }
                else if (happy)
                {
                    rig.leftBrow.localRotation = Quaternion.Euler(0f, 0f, 8f);
                    rig.rightBrow.localRotation = Quaternion.Euler(0f, 0f, -8f);
                    rig.leftBrow.localPosition = baseBrowPosL + new Vector3(0f, 0.015f, 0f);
                    rig.rightBrow.localPosition = baseBrowPosR + new Vector3(0f, 0.015f, 0f);
                }
                else
                {
                    rig.leftBrow.localRotation = Quaternion.identity;
                    rig.rightBrow.localRotation = Quaternion.identity;
                    rig.leftBrow.localPosition = baseBrowPosL;
                    rig.rightBrow.localPosition = baseBrowPosR;
                }
            }

            if (rig.mouth != null)
            {
                if (worried)
                    rig.mouth.localScale = new Vector3(baseMouthScale.x * 0.7f, baseMouthScale.y * 2.2f, baseMouthScale.z);
                else if (happy)
                    rig.mouth.localScale = new Vector3(baseMouthScale.x * 1.4f, baseMouthScale.y * 1.3f, baseMouthScale.z);
                else
                    rig.mouth.localScale = baseMouthScale;
            }
        }
    }
}
