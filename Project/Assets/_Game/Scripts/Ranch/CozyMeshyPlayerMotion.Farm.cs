using UnityEngine;

namespace CozyMowRanch
{
    internal enum FarmAction { None, Reap, Pick, Axe, Sow, Water, Feed }

    public partial class CozyMeshyPlayerMotion
    {
        // Overlay only the upper body. Leave foot placement and locomotion to the controller.
        private Transform _spine, _head, _arm, _elbow, _wrist, _freeArm, _freeElbow, _freeWrist;
        private Transform _prop, _basket;
        private Vector3 _basketRest;
        private Quaternion _basketAngle;
        private RanchV10System _farm;
        private FarmAction _action;
        private float _elapsed, _duration, _breath, _stride, _load;
        private int _bursts;

        private void CacheFarmRig()
        {
            _action = FarmAction.None;
            _spine = null;
            if (_animator == null || !_animator.isHuman || _animator.runtimeAnimatorController == null) return;
            _spine = _animator.GetBoneTransform(HumanBodyBones.Spine);
            _head = _animator.GetBoneTransform(HumanBodyBones.Head);
            _arm = _animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            _elbow = _animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            _wrist = _animator.GetBoneTransform(HumanBodyBones.RightHand);
            _freeArm = _animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            _freeElbow = _animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            _freeWrist = _animator.GetBoneTransform(HumanBodyBones.LeftHand);
        }

        internal bool BindFarm(RanchV10System farm, Transform basket)
        {
            if (_spine == null || _head == null || _arm == null || _elbow == null || _wrist == null ||
                _freeArm == null || _freeElbow == null || _freeWrist == null) return false;
            _farm = farm;
            _basket = basket;
            if (basket != null)
            {
                _basketRest = basket.localPosition;
                _basketAngle = basket.localRotation;
            }
            return true;
        }

        internal void UnbindFarm()
        {
            ResetFarmPose();
            _farm = null;
            _prop = null;
            _basket = null;
            _load = 0;
        }

        private void OnDisable() => ResetFarmPose();

        private void ResetFarmPose()
        {
            if (_prop != null) _prop.gameObject.SetActive(false);
            if (_basket != null) _basket.SetLocalPositionAndRotation(_basketRest, _basketAngle);
            _action = FarmAction.None;
        }

        internal bool PlayFarmAction(FarmAction action)
        {
            if (action == FarmAction.None || _farm == null || _spine == null || !isActiveAndEnabled || !_animator.isActiveAndEnabled) return false;
            // Plot clearing requests a tool every tick. Finish a stroke before accepting another.
            if (_action == action && _elapsed < _duration * 0.86f) return true;
            if ((_action == FarmAction.Sow || _action == FarmAction.Water) && _bursts == 0 &&
                action != FarmAction.Sow && action != FarmAction.Water) return true;
            _action = action;
            _elapsed = 0;
            _bursts = 0;
            _duration = action == FarmAction.Reap ? 0.30f : action == FarmAction.Water ? 0.54f :
                action == FarmAction.Pick || action == FarmAction.Axe ? 0.46f : 0.40f;
            _farm.EquipFarmProp(transform, ref _prop, action);
            return true;
        }

        private static float Ease(float start, float end, float time) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, time));

        private void TickFarmPose(float dt)
        {
            if (_farm == null || _spine == null || !_animator.isActiveAndEnabled) return;
            float walk = Mathf.Clamp01(_smoothedSpeed * 0.42f);
            _breath += dt * 2.45f;
            _stride += dt * Mathf.Min(15, _smoothedSpeed * 4.1f);
            float sway = Mathf.Sin(_stride) * walk;
            float bounce = Mathf.Cos(2 * _stride) * walk;
            float breath = Mathf.Sin(_breath) * (1 - walk);
            _load = Mathf.MoveTowards(_load, _basket != null && _farm.BagCount > 0 ? 1 : 0, dt * 4);
            if (_basket != null)
            {
                _basket.SetLocalPositionAndRotation(_basketRest + new Vector3(0.015f*sway,
                    0.008f*breath + 0.022f*bounce - 0.012f*_load, 0),
                    _basketAngle * Quaternion.Euler(3*bounce - 4*_load, 0, 4*sway));
            }

            if (_action != FarmAction.None && (_elapsed += dt) >= _duration)
            {
                _action = FarmAction.None;
                if (_prop != null) _prop.gameObject.SetActive(false);
            }
            float t = _action == FarmAction.None ? 0 : _elapsed / _duration;
            bool pour = _action == FarmAction.Water;
            bool sweep = _action == FarmAction.Reap;
            bool throwSeed = _action == FarmAction.Sow || _action == FarmAction.Feed;
            float weight = Ease(0, 0.22f, t) * (1 - Ease(0.73f, 1, t));
            float strike = Ease(0.26f, 0.62f, t);
            float turn = sweep ? Mathf.Lerp(32, -46, strike) :
                pour ? 9 : throwSeed ? Mathf.Lerp(24,-24,strike) : Mathf.Lerp(24,-20,strike);
            float bend = pour ? 18 : sweep ? 24 : throwSeed ? 12 : Mathf.Lerp(-10, 32, strike);
            Quaternion basis = transform.rotation;
            Quaternion inverse = Quaternion.Inverse(basis);
            _spine.rotation = basis * Quaternion.Euler(1.6f*breath + 7*_load + bend*weight,
                turn*weight, -2*sway - 6*weight) * inverse * _spine.rotation;
            _head.rotation = basis * Quaternion.Euler(-0.8f*breath + weight*(8 - 0.50f*bend),
                -turn*weight*0.56f, 1.5f*sway) * inverse * _head.rotation;
            if (_action == FarmAction.None) return;

            Vector3 reach;
            Quaternion angle;
            if (pour)
            {
                reach = new Vector3(0.12f, -0.43f, 0.88f);
                angle = Quaternion.Euler(6 + 27*Ease(0.17f,0.46f,t)*(1-Ease(0.66f,0.9f,t)), 0, -5);
            }
            else if (throwSeed)
            {
                reach = Vector3.Lerp(new Vector3(0.58f,-0.68f,-0.30f),new Vector3(-0.28f,-0.05f,0.95f),strike);
                angle = Quaternion.identity;
            }
            else if (sweep)
            {
                float arc = Mathf.Lerp(1.1f, -0.93f, strike);
                reach = new Vector3(Mathf.Sin(arc)*0.62f,-0.74f,Mathf.Cos(arc)*0.68f);
                float down = Mathf.Asin(Mathf.Clamp01((_wrist.position.y - transform.position.y - 0.11f)/0.54f));
                angle = Quaternion.Euler(0,arc*76,0)*Quaternion.Euler(Mathf.Min(40f,down*Mathf.Rad2Deg),0,0);
            }
            else
            {
                float arc = Mathf.Lerp(-0.84f, 1.22f, strike);
                reach = new Vector3(_action == FarmAction.Axe ? 0.44f-strike*0.6f : 0.18f,
                    -Mathf.Sin(arc),Mathf.Cos(arc));
                angle = Quaternion.identity;
            }

            Aim(_arm,_elbow,_wrist,basis*reach,basis*new Vector3(1,-0.7f,-0.6f),weight);
            Aim(_freeArm,_freeElbow,_freeWrist,basis*(pour ? new Vector3(0.56f,-0.49f,0.67f) :
                new Vector3(-0.48f,-0.58f,0.51f-strike)),basis*new Vector3(-1,-1,-0.4f),weight*0.85f);
            Vector3 grip = _wrist.position + (_wrist.position - _elbow.position).normalized*0.044f;
            if (_action == FarmAction.Pick || _action == FarmAction.Axe)
            {
                // Limit the low tip of the blade at impact, including on the stone path.
                bool pick = _action == FarmAction.Pick;
                float edge = pick ? 0.29f : 0.17f;
                float length = pick ? 0.49f : 0.685f;
                float ground = transform.position.y + 0.058f;
                float limit = Mathf.Asin(Mathf.Clamp01((grip.y-ground)/Mathf.Sqrt(edge*edge+length*length)))
                    - Mathf.Atan2(edge,length);
                float pitch = Mathf.Min(limit*Mathf.Rad2Deg,Mathf.Lerp(-80,56,strike));
                angle = Quaternion.Euler(0, pick ? 0 : 40-65*strike, 0)*Quaternion.Euler(pitch,0,0);
            }
            if (_prop != null && _prop.gameObject.activeSelf)
            {
                _prop.SetPositionAndRotation(grip,basis*angle);
                _prop.localScale = Vector3.one * (Ease(0,0.12f,t)*(1-Ease(0.82f,1,t)));
            }
            if (pour && _bursts < 5 && t >= 0.34f + 0.088f*_bursts)
            {
                _farm.ReleaseFarmBurst(true, _prop.TransformPoint(RanchV10System.Spout), transform.forward);
                _bursts++;
            }
            else if (_action == FarmAction.Sow && t >= 0.50f && _bursts == 0)
            {
                _farm.ReleaseFarmBurst(false, grip, transform.forward);
                _bursts++;
            }
        }

        // Cosine rule for the elbow. Clamp the wrist inside the two bone lengths.
        private static void Aim(Transform shoulder, Transform elbow, Transform hand, Vector3 reach, Vector3 pole, float blend)
        {
            Vector3 origin = shoulder.position;
            float a = Vector3.Distance(origin, elbow.position), b = Vector3.Distance(elbow.position, hand.position);
            if (a < 0.001f || b < 0.001f) return;
            Vector3 axis = reach.normalized;
            float length = Mathf.Clamp(reach.magnitude*(a+b), Mathf.Abs(a-b)+0.001f, (a+b)*0.995f);
            float along = (a*a - b*b + length*length)/(2*length);
            Vector3 offset = Vector3.ProjectOnPlane(pole,axis).normalized*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            Quaternion upper = shoulder.localRotation, lower = elbow.localRotation;
            shoulder.rotation = Quaternion.FromToRotation(elbow.position-origin,axis*along+offset)*shoulder.rotation;
            elbow.rotation = Quaternion.FromToRotation(hand.position-elbow.position,origin+axis*length-elbow.position)*elbow.rotation;
            shoulder.localRotation = Quaternion.Slerp(upper,shoulder.localRotation,blend);
            elbow.localRotation = Quaternion.Slerp(lower,elbow.localRotation,blend);
        }
    }
}
