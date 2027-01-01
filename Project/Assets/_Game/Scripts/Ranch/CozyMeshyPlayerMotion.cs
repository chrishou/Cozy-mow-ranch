using UnityEngine;

namespace CozyMowRanch
{
    /// <summary>
    /// Zero-GC locomotion & action animator driver for Meshy humanoid characters (player, helpers, shoppers).
    /// Drives Animator parameters (Speed / IsCarrying / IsPushMowing / IsDriving / IsWorking + one-shot triggers)
    /// when bound to AC_PlayerFoot, safely ignoring missing parameters on legacy controllers.
    /// Keeps a child-only procedural bounce fallback that NEVER overwrites root XZ position or yaw!
    /// </summary>
    public partial class CozyMeshyPlayerMotion : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsCarryingHash = Animator.StringToHash("IsCarrying");
        private static readonly int IsPushMowingHash = Animator.StringToHash("IsPushMowing");
        private static readonly int IsDrivingHash = Animator.StringToHash("IsDriving");
        private static readonly int IsWorkingHash = Animator.StringToHash("IsWorking");
        private static readonly int TreatHealHash = Animator.StringToHash("TreatHeal");
        private static readonly int ShoutMegaphoneHash = Animator.StringToHash("ShoutMegaphone");
        private static readonly int HappyCheerHash = Animator.StringToHash("HappyCheer");
        private static readonly int FeedTossHash = Animator.StringToHash("FeedToss");
        private static readonly int BroomSwingHash = Animator.StringToHash("BroomSwing");
        private static readonly int VictorySpinHash = Animator.StringToHash("VictorySpin");
        private static readonly int AngryStompHash = Animator.StringToHash("AngryStomp");
        private static readonly int WipeSweatHash = Animator.StringToHash("WipeSweat");
        private static readonly int OffDutyStretchHash = Animator.StringToHash("OffDutyStretch");
        private static readonly int IdleStateHash = Animator.StringToHash("Idle");
        private static readonly int WalkStateHash = Animator.StringToHash("Walk");
        private static readonly int RunStateHash = Animator.StringToHash("Run");
        private static readonly int CarryIdleStateHash = Animator.StringToHash("Carry_Idle");
        private static readonly int CarryRunStateHash = Animator.StringToHash("Carry_Run");
        private static readonly int EmptyUpperStateHash = Animator.StringToHash("Empty");
        private static readonly int ShoutUpperStateHash = Animator.StringToHash("Shout_Upper");
        private static readonly int ShoutMegaphoneStateHash = Animator.StringToHash("Shout_Megaphone");
        private static readonly int TreatHealStateHash = Animator.StringToHash("Treat_Heal");
        private static readonly int HappyCheerStateHash = Animator.StringToHash("Happy_Cheer");
        private static readonly int FeedTossStateHash = Animator.StringToHash("Feed_Toss");
        private static readonly int BroomSwingStateHash = Animator.StringToHash("Broom_Swing");
        private static readonly int VictorySpinStateHash = Animator.StringToHash("Victory_Spin");
        private static readonly int AngryStompStateHash = Animator.StringToHash("Angry_Stomp");
        private static readonly int WipeSweatStateHash = Animator.StringToHash("Wipe_Sweat");
        private static readonly int OffDutyStretchStateHash = Animator.StringToHash("OffDuty_Stretch");
        private static readonly int[] IdleVariantStateHashes =
        {
            Animator.StringToHash("Idle_Var_02"),
            Animator.StringToHash("Idle_Var_03"),
            Animator.StringToHash("Idle_Var_04"),
            Animator.StringToHash("Idle_Var_06"),
            Animator.StringToHash("Idle_Var_07"),
            Animator.StringToHash("Idle_Var_12"),
            Animator.StringToHash("Idle_Var_15"),
        };
        private float _idleStillTimer;
        private float _nextIdleVarDelay = 6.5f;
        private int _idleVarIdx;

        private Animator _animator;
        private Transform _animChild;
        private Vector3 _childBaseLocalPos;
        private Quaternion _childBaseLocalRot;
        private Vector3 _lastRootPos;
        private float _smoothedSpeed;
        private float _walkPhase;
        private bool _initialized;

        private bool _hasSpeed;
        private bool _hasIsCarrying;
        private bool _hasIsPushMowing;
        private bool _hasIsDriving;
        private bool _hasIsWorking;
        private bool _hasTreatHeal;
        private bool _hasShoutMegaphone;
        private bool _hasHappyCheer;
        private bool _hasFeedToss;
        private bool _hasBroomSwing;
        private bool _hasVictorySpin;
        private bool _hasAngryStomp;
        private bool _hasWipeSweat;
        private bool _hasOffDutyStretch;

        private bool _carrying;
        private bool _pushMowing;
        private bool _driving;
        private bool _working;
        private int _upperBodyLayerIdx = -1;
        private float _upperBodyWeight;
        private float _oneShotTimer;
        private bool _oneShotActive;
        private bool _oneShotUsesUpperBody;

        private void OnEnable()
        {
            _animator = GetComponentInChildren<Animator>(true);
            _animChild = transform.Find("Model");
            if (_animChild == null && transform.childCount > 0)
            {
                for (int i = 0; i < transform.childCount; i++)
                {
                    Transform ch = transform.GetChild(i);
                    if (!ch.name.Contains("BlobShadow")) { _animChild = ch; break; }
                }
            }
            if (_animChild != null)
            {
                _childBaseLocalPos = _animChild.localPosition;
                _childBaseLocalRot = _animChild.localRotation;
            }
            _lastRootPos = transform.position;
            _smoothedSpeed = 0f;
            _carrying = false;
            _pushMowing = false;
            _driving = false;
            _working = false;
            _initialized = true;
            CacheAnimatorParams();
            CacheFarmRig();
            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                _animator.applyRootMotion = false;
                _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                if (_hasSpeed) _animator.SetFloat(SpeedHash, 0f);
                if (_hasIsCarrying) _animator.SetBool(IsCarryingHash, false);
                if (_hasIsPushMowing) _animator.SetBool(IsPushMowingHash, false);
                if (_hasIsDriving) _animator.SetBool(IsDrivingHash, false);
                if (_hasIsWorking) _animator.SetBool(IsWorkingHash, false);
                if (_upperBodyLayerIdx >= 0) _animator.SetLayerWeight(_upperBodyLayerIdx, 0f);
            }
            _upperBodyWeight = 0f;
            _oneShotTimer = 0f;
            _oneShotActive = false;
            _oneShotUsesUpperBody = false;
        }

        private void CacheAnimatorParams()
        {
            _hasSpeed = _hasIsCarrying = _hasIsPushMowing = _hasIsDriving = _hasIsWorking = false;
            _hasTreatHeal = _hasShoutMegaphone = _hasHappyCheer = false;
            _hasFeedToss = _hasBroomSwing = _hasVictorySpin = _hasAngryStomp = _hasWipeSweat = _hasOffDutyStretch = false;
            _upperBodyLayerIdx = -1;
            if (_animator == null || _animator.runtimeAnimatorController == null) return;
            _upperBodyLayerIdx = _animator.GetLayerIndex("UpperBody");
            var ps = _animator.parameters;
            for (int i = 0; i < ps.Length; i++)
            {
                int h = ps[i].nameHash;
                if (h == SpeedHash) _hasSpeed = true;
                else if (h == IsCarryingHash) _hasIsCarrying = true;
                else if (h == IsPushMowingHash) _hasIsPushMowing = true;
                else if (h == IsDrivingHash) _hasIsDriving = true;
                else if (h == IsWorkingHash) _hasIsWorking = true;
                else if (h == TreatHealHash) _hasTreatHeal = true;
                else if (h == ShoutMegaphoneHash) _hasShoutMegaphone = true;
                else if (h == HappyCheerHash) _hasHappyCheer = true;
                else if (h == FeedTossHash) _hasFeedToss = true;
                else if (h == BroomSwingHash) _hasBroomSwing = true;
                else if (h == VictorySpinHash) _hasVictorySpin = true;
                else if (h == AngryStompHash) _hasAngryStomp = true;
                else if (h == WipeSweatHash) _hasWipeSweat = true;
                else if (h == OffDutyStretchHash) _hasOffDutyStretch = true;
            }
        }

        public void SetCarry(bool value)
        {
            if (_carrying == value) return;
            _carrying = value;
            if (_animator != null && _hasIsCarrying && _animator.isActiveAndEnabled)
                _animator.SetBool(IsCarryingHash, value);
        }

        public void SetPushMowing(bool value)
        {
            if (_pushMowing == value) return;
            _pushMowing = value;
            if (_animator != null && _hasIsPushMowing && _animator.isActiveAndEnabled)
                _animator.SetBool(IsPushMowingHash, value);
        }

        public void SetDriving(bool value)
        {
            if (_driving == value) return;
            _driving = value;
            if (_animator != null && _hasIsDriving && _animator.isActiveAndEnabled)
                _animator.SetBool(IsDrivingHash, value);
        }

        public void SetWorking(bool value)
        {
            if (_working == value) return;
            _working = value;
            if (_animator != null && _hasIsWorking && _animator.isActiveAndEnabled)
                _animator.SetBool(IsWorkingHash, value);
        }

        public void TriggerTreatHeal()
        {
            PlayOneShotState(TreatHealStateHash, TreatHealHash, _hasTreatHeal, 1.25f);
        }

        public void TriggerShoutMegaphone()
        {
            if (_animator == null || !_animator.isActiveAndEnabled || _animator.runtimeAnimatorController == null) return;
            // 优先走 UpperBody 上下半身分离层（下半身继续走/跑，上半身举喇叭喊话！）
            if (_upperBodyLayerIdx >= 0 && _animator.HasState(_upperBodyLayerIdx, ShoutUpperStateHash))
            {
                _oneShotTimer = 1.40f;
                _oneShotActive = true;
                _oneShotUsesUpperBody = true;
                _upperBodyWeight = 1f;
                _animator.SetLayerWeight(_upperBodyLayerIdx, 1f);
                _animator.CrossFadeInFixedTime(ShoutUpperStateHash, 0.08f, _upperBodyLayerIdx, 0f);
                return;
            }
            PlayOneShotState(ShoutMegaphoneStateHash, ShoutMegaphoneHash, _hasShoutMegaphone, 1.40f);
        }

        public void TriggerHappyCheer()
        {
            PlayOneShotState(HappyCheerStateHash, HappyCheerHash, _hasHappyCheer, 1.25f);
        }

        public void TriggerFeedToss()
        {
            PlayOneShotState(FeedTossStateHash, FeedTossHash, _hasFeedToss, 1.05f);
        }

        public void TriggerBroomSwing()
        {
            PlayOneShotState(BroomSwingStateHash, BroomSwingHash, _hasBroomSwing, 1.15f);
        }

        public void TriggerVictorySpin()
        {
            PlayOneShotState(VictorySpinStateHash, VictorySpinHash, _hasVictorySpin, 1.35f);
        }

        public void TriggerAngryStomp()
        {
            PlayOneShotState(AngryStompStateHash, AngryStompHash, _hasAngryStomp, 1.15f);
        }

        public void TriggerWipeSweat()
        {
            PlayOneShotState(WipeSweatStateHash, WipeSweatHash, _hasWipeSweat, 1.20f);
        }

        public void TriggerOffDutyStretch()
        {
            PlayOneShotState(OffDutyStretchStateHash, OffDutyStretchHash, _hasOffDutyStretch, 1.40f);
        }

        private void PlayOneShotState(int stateHash, int triggerHash, bool hasTrigger, float duration)
        {
            if (_animator == null || !_animator.isActiveAndEnabled || _animator.runtimeAnimatorController == null) return;
            _oneShotTimer = duration;
            _oneShotActive = true;
            _oneShotUsesUpperBody = false;
            // Drop UpperBody carry overlay immediately so carrying arms never swallow Shout/Heal/Cheer!
            if (_upperBodyLayerIdx >= 0)
            {
                _upperBodyWeight = 0f;
                _animator.SetLayerWeight(_upperBodyLayerIdx, 0f);
            }
            if (_animator.HasState(0, stateHash))
            {
                if (hasTrigger) _animator.ResetTrigger(triggerHash);
                _animator.CrossFadeInFixedTime(stateHash, 0.08f, 0, 0f);
            }
            else if (hasTrigger)
            {
                _animator.SetTrigger(triggerHash);
            }
        }

        private void LateUpdate()
        {
            if (!_initialized) return;
            float dt = Time.deltaTime;
            if (dt <= 0.0001f) return;

            Vector3 curPos = transform.position;
            float dx = curPos.x - _lastRootPos.x;
            float dz = curPos.z - _lastRootPos.z;
            float rawSpeed = Mathf.Sqrt(dx * dx + dz * dz) / dt;
            _lastRootPos = curPos;

            // Clamp teleport spikes and smooth for crisp Idle/Walk/Run transitions
            if (rawSpeed > 25f) rawSpeed = 0f;
            _smoothedSpeed = Mathf.Lerp(_smoothedSpeed, rawSpeed, Mathf.Clamp01(dt * 14f));

            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                if (_hasSpeed) _animator.SetFloat(SpeedHash, _smoothedSpeed);
                // Natural calm idle cycling when standing completely still & empty-handed
                if (!_oneShotActive && !_carrying && !_driving && !_pushMowing && !_working && _smoothedSpeed < 0.08f)
                {
                    _idleStillTimer += dt;
                    if (_idleStillTimer >= _nextIdleVarDelay)
                    {
                        _idleStillTimer = 0f;
                        _nextIdleVarDelay = 6.0f + ((_idleVarIdx * 3) % 5) * 0.9f;
                        int pick = IdleVariantStateHashes[_idleVarIdx % IdleVariantStateHashes.Length];
                        _idleVarIdx++;
                        if (_animator.HasState(0, pick))
                            _animator.CrossFadeInFixedTime(pick, 0.24f, 0, 0f);
                    }
                }
                else
                {
                    _idleStillTimer = 0f;
                }
                if (_oneShotActive)
                {
                    _oneShotTimer -= dt;
                    if (_oneShotTimer <= 0f)
                    {
                        bool wasUpper = _oneShotUsesUpperBody;
                        _oneShotTimer = 0f;
                        _oneShotActive = false;
                        _oneShotUsesUpperBody = false;
                        if (wasUpper)
                        {
                            // 上下半身分离喊话结束：仅将 UpperBody 切回 Empty 并平滑淡出，Base Layer 全程无缝持续走/跑！
                            if (_upperBodyLayerIdx >= 0 && _animator.HasState(_upperBodyLayerIdx, EmptyUpperStateHash))
                                _animator.CrossFadeInFixedTime(EmptyUpperStateHash, 0.10f, _upperBodyLayerIdx, 0f);
                        }
                        else if (!_driving && !_pushMowing && !_working)
                        {
                            // 全身一次性动作结束时平滑切回当前移动/持物状态
                            int returnHash = _carrying
                                ? (_smoothedSpeed >= 0.22f ? CarryRunStateHash : CarryIdleStateHash)
                                : (_smoothedSpeed >= 2.8f ? RunStateHash : (_smoothedSpeed >= 0.20f ? WalkStateHash : IdleStateHash));
                            if (_animator.HasState(0, returnHash))
                                _animator.CrossFadeInFixedTime(returnHash, 0.12f, 0);
                        }
                    }
                }
                // Strictly gate UpperBody Carry/Shout Override layer weight so empty-handed Idle/Walk/Run
                // and full-body actions (Drive/PushMow/Work) NEVER get overwritten!
                if (_upperBodyLayerIdx >= 0)
                {
                    bool wantUpperShout = _oneShotActive && _oneShotUsesUpperBody && !_driving && !_pushMowing && !_working;
                    bool wantUpperCarry = _carrying && !_driving && !_pushMowing && !_working && !_oneShotActive;
                    float targetW = (wantUpperShout || wantUpperCarry) ? 1f : 0f;
                    if (!Mathf.Approximately(_upperBodyWeight, targetW))
                    {
                        _upperBodyWeight = Mathf.MoveTowards(_upperBodyWeight, targetW, dt * 10f);
                        _animator.SetLayerWeight(_upperBodyLayerIdx, _upperBodyWeight);
                    }
                }
                TickFarmPose(dt);
                return;
            }

            // Safe fallback procedural bounce strictly on child visual mesh (NEVER modifies root X/Z/Yaw!)
            if (_animChild == null) return;
            if (_smoothedSpeed > 0.25f)
            {
                _walkPhase += dt * Mathf.Clamp(_smoothedSpeed * 2.4f, 8f, 15f);
                float hop = Mathf.Abs(Mathf.Sin(_walkPhase)) * 0.09f;
                float roll = Mathf.Sin(_walkPhase) * 5.5f;
                _animChild.localPosition = new Vector3(_childBaseLocalPos.x, _childBaseLocalPos.y + hop, _childBaseLocalPos.z);
                _animChild.localRotation = _childBaseLocalRot * Quaternion.Euler(4f, 0f, roll);
            }
            else
            {
                _animChild.localPosition = Vector3.Lerp(_animChild.localPosition, _childBaseLocalPos, Mathf.Clamp01(dt * 10f));
                _animChild.localRotation = Quaternion.Slerp(_animChild.localRotation, _childBaseLocalRot, Mathf.Clamp01(dt * 12f));
            }
        }
    }
}
