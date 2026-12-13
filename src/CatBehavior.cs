using System;
using System.Drawing;
using System.Windows.Forms;

namespace PisicaDesktop
{
    // Encapsulates Olaf's personality, real-time idle durations, physics, particles, and cursor reactions.
    internal sealed class CatBehavior
    {
        private readonly AppSettings _settings;
        private readonly Random _rng = new Random();
        private readonly Particle[] _particles = new Particle[5];

        private int _scale;
        private int _winW;
        private int _winH;
        private int _particleHeadroom;
        private Rectangle _workArea;
        private Rectangle _screenBounds;

        private float _velX;
        private float _velY;
        private int _stateEndTick;
        private bool _manualPoseActive;
        private int _animTick;
        private int _walkSubStep;
        private int _standPhase;
        private int _rearLandWaveTicks;
        private int _sleepZCooldown;

        // Cursor interaction state
        private Point _lastCursorPos;
        private int _petRubScore;
        private int _petCooldownTicks;
        private int _chaseCooldownTicks;
        private int _startleCooldownTicks;
        private int _cursorLureTicks;
        private int _lastJumpLaunchTick;

        public CatState State { get; private set; }
        public string CurrentFrame { get; private set; }
        public float PosX { get; set; }
        public float PosY { get; set; }
        public bool FacingLeft { get; set; }
        public bool Paused { get; set; }
        public bool LockCurrentPose { get; set; }
        public Particle[] Particles { get { return _particles; } }

        public CatBehavior(AppSettings settings)
        {
            _settings = settings;
            _lastCursorPos = Cursor.Position;
            State = CatState.Walk;
            CurrentFrame = "walk_0";
        }

        public void SyncDimensions(int scale, int winW, int winH, int headroom)
        {
            _scale = scale;
            _winW = winW;
            _winH = winH;
            _particleHeadroom = headroom;
        }

        public void RefreshScreenBounds()
        {
            Screen scr = Screen.PrimaryScreen;
            _workArea = scr.WorkingArea;
            _screenBounds = scr.Bounds;
        }

        public float GetGroundY()
        {
            int bottomTarget = _settings.OverTaskbar ? (_screenBounds.Bottom - 2) : _workArea.Bottom;
            return bottomTarget - _winH + _scale;
        }

        public void PlaceInitialPosition()
        {
            RefreshScreenBounds();
            PosX = _workArea.Left + Math.Max(40, (_workArea.Width - _winW) * 0.72f);
            PosY = GetGroundY();
            FacingLeft = true;
            EnterState(CatState.Walk, false);
        }

        public void ClampPosX()
        {
            float minX = _workArea.Left + 2;
            float maxX = _workArea.Right - _winW - 2;
            if (PosX < minX) PosX = minX;
            if (PosX > maxX) PosX = maxX;
        }

        public void SnapToGroundIfIdle()
        {
            if (State != CatState.Dragged && State != CatState.Falling
                && State != CatState.Startled && State != CatState.JumpToCursor)
            {
                PosY = GetGroundY();
            }
        }

        public bool HasActiveParticles()
        {
            for (int i = 0; i < _particles.Length; i++)
                if (_particles[i].Active) return true;
            return false;
        }

        public void SpawnParticle(ParticleKind kind)
        {
            for (int i = 0; i < _particles.Length; i++)
            {
                if (_particles[i].Active) continue;
                _particles[i].Active = true;
                _particles[i].Kind = kind;
                float headOffsetX = FacingLeft ? (_winW * 0.28f) : (_winW * 0.56f);
                if (kind == ParticleKind.Heart)
                {
                    _particles[i].X = (_winW * 0.44f) + _rng.Next(-9 * _scale, 9 * _scale);
                    _particles[i].Y = _particleHeadroom + 2 * _scale;
                    _particles[i].Vy = -0.85f * _scale;
                    _particles[i].MaxLife = 15;
                }
                else if (kind == ParticleKind.Zzz)
                {
                    _particles[i].X = headOffsetX + _rng.Next(-3 * _scale, 4 * _scale);
                    _particles[i].Y = _particleHeadroom + 10 * _scale;
                    _particles[i].Vy = -0.45f * _scale;
                    _particles[i].MaxLife = 20;
                }
                else
                {
                    _particles[i].X = headOffsetX;
                    _particles[i].Y = _particleHeadroom - 1 * _scale;
                    _particles[i].Vy = -0.25f * _scale;
                    _particles[i].MaxLife = 11;
                }
                _particles[i].Phase = (float)(_rng.NextDouble() * Math.PI * 2);
                _particles[i].Life = 0;
                return;
            }
        }

        public void PetCat()
        {
            if (State == CatState.Dragged || State == CatState.Falling) return;
            Paused = false;
            PosY = GetGroundY();
            _petCooldownTicks = 25;
            EnterState(CatState.Happy, false);
            SpawnParticle(ParticleKind.Heart);
            SpawnParticle(ParticleKind.Heart);
        }

        public void StartDragging()
        {
            EnterState(CatState.Dragged, false);
        }

        public void DropFromDrag()
        {
            if (PosY < GetGroundY() - 2)
            {
                _velY = 0f;
                EnterState(CatState.Falling, false);
            }
            else
            {
                PosY = GetGroundY();
                EnterState(CatState.Sit, false);
            }
        }

        public void TriggerJumpToPoint(Point targetCursor)
        {
            if (Paused || State == CatState.Dragged) return;
            if ((LockCurrentPose || State == CatState.Sleep) &&
                Math.Abs(targetCursor.X - (PosX + _winW * 0.5f)) > _winW * 1.4f)
            {
                return;
            }
            int now = Environment.TickCount;
            if (now - _lastJumpLaunchTick < 220) return;
            _lastJumpLaunchTick = now;

            RefreshScreenBounds();
            float groundY = GetGroundY();
            float catCenterX = PosX + _winW * 0.5f;
            float dx = targetCursor.X - catCenterX;
            float dyAbove = groundY - targetCursor.Y;

            float scaleF = _scale / 3.0f;
            float desiredHop = Math.Max(42f * scaleF, Math.Min(82f * scaleF, 45f * scaleF + Math.Max(0f, dyAbove) * 0.08f));
            float gravity = 0.72f * scaleF;
            _velY = -(float)Math.Sqrt(2.0 * gravity * desiredHop);

            float nudgeDist = Math.Max(-55f * scaleF, Math.Min(55f * scaleF, dx * 0.25f));
            float airTicks = Math.Max(14f, (-2.0f * _velY) / gravity);
            _velX = nudgeDist / airTicks;

            _rearLandWaveTicks = 16;
            bool closeReward = (Math.Abs(dx) < _winW * 1.4f && dyAbove > -40f && dyAbove < 280f);
            FacingLeft = false;

            EnterState(CatState.JumpToCursor, false);
            SpawnParticle(closeReward ? ParticleKind.Heart : ParticleKind.Exclaim);
        }

        public void EnterState(CatState next, bool fromMenu)
        {
            State = next;
            _manualPoseActive = fromMenu;
            _animTick = 0;
            _walkSubStep = 0;
            _standPhase = 0;

            int durationMs;
            switch (next)
            {
                case CatState.Walk:
                    durationMs = fromMenu ? _rng.Next(15000, 28000) : _rng.Next(5000, 14000);
                    CurrentFrame = "walk_0";
                    break;

                case CatState.ChaseMouse:
                    durationMs = 5500;
                    CurrentFrame = "walk_0";
                    break;

                case CatState.JumpToCursor:
                    durationMs = 5000;
                    CurrentFrame = "rear_1";
                    if (_velY >= -0.1f && Math.Abs(PosY - GetGroundY()) < 4f)
                    {
                        float sf = _scale / 3.0f;
                        _velY = -(float)Math.Sqrt(2.0 * (0.72f * sf) * (54f * sf));
                        _velX = 0f;
                        _rearLandWaveTicks = 16;
                        FacingLeft = false;
                    }
                    break;

                case CatState.PawBat:
                    durationMs = fromMenu ? 6000 : 1800;
                    CurrentFrame = "bat_0";
                    break;

                case CatState.Stand:
                    durationMs = fromMenu ? _rng.Next(45000, 90000) : _rng.Next(6000, 14000);
                    CurrentFrame = "stand_right";
                    break;

                case CatState.Sit:
                    durationMs = fromMenu ? _rng.Next(120000, 240000) : _rng.Next(20000, 55000);
                    CurrentFrame = (_rng.Next(2) == 0) ? "sit_0" : "sit_look_front";
                    break;

                case CatState.Loaf:
                    durationMs = fromMenu ? _rng.Next(180000, 300000) : _rng.Next(35000, 90000);
                    CurrentFrame = "loaf_0";
                    break;

                case CatState.Lounge:
                    durationMs = fromMenu ? _rng.Next(180000, 300000) : _rng.Next(30000, 75000);
                    CurrentFrame = "lounge_0";
                    break;

                case CatState.Sleep:
                    durationMs = fromMenu ? _rng.Next(300000, 600000) : _rng.Next(60000, 180000);
                    CurrentFrame = "sleep_0";
                    _sleepZCooldown = 3;
                    break;

                case CatState.Groom:
                    durationMs = fromMenu ? _rng.Next(18000, 30000) : _rng.Next(6000, 14000);
                    CurrentFrame = "groom_0";
                    break;

                case CatState.Happy:
                    durationMs = 2400;
                    CurrentFrame = "happy_0";
                    break;

                case CatState.Startled:
                    durationMs = 650;
                    CurrentFrame = "stand_surprised";
                    break;

                case CatState.Dragged:
                case CatState.Falling:
                default:
                    durationMs = 3600000;
                    CurrentFrame = (next == CatState.Dragged) ? "drag_0" : "drag_1";
                    break;
            }

            _stateEndTick = Environment.TickCount + durationMs;
        }

        public int GetDesiredTimerIntervalMs()
        {
            bool particles = HasActiveParticles();
            switch (State)
            {
                case CatState.JumpToCursor: return 28;
                case CatState.ChaseMouse:   return 36;
                case CatState.Walk:         return (_settings.SpeedMode == 0) ? 65 : (_settings.SpeedMode == 2 ? 38 : 50);
                case CatState.Falling:
                case CatState.Startled:     return 33;
                case CatState.Dragged:      return 140;
                case CatState.PawBat:
                case CatState.Happy:        return 150;
                case CatState.Groom:        return 260;
                case CatState.Sleep:        return particles ? 170 : 550;
                default:
                    if (particles) return 140;
                    if (_settings.MouseInteractive || _settings.ChaseCursor) return 130;
                    return 420;
            }
        }

        public void Tick()
        {
            if (Paused) return;
            _animTick++;
            UpdateParticles();
            ProcessCursorInteraction();

            switch (State)
            {
                case CatState.Walk:         StepWalk(); break;
                case CatState.ChaseMouse:   StepChaseMouse(); break;
                case CatState.JumpToCursor: StepJumpToCursor(); break;
                case CatState.PawBat:       StepPawBat(); break;
                case CatState.Stand:        StepStand(); break;
                case CatState.Sit:          StepSit(); break;
                case CatState.Loaf:         StepLoaf(); break;
                case CatState.Lounge:       StepLounge(); break;
                case CatState.Sleep:        StepSleep(); break;
                case CatState.Groom:        StepGroom(); break;
                case CatState.Happy:        StepHappy(); break;
                case CatState.Startled:     StepStartled(); break;
                case CatState.Dragged:      CurrentFrame = (_animTick % 2 == 0) ? "drag_0" : "drag_1"; break;
                case CatState.Falling:      StepFalling(); break;
            }
        }

        private bool IsStateExpired()
        {
            if (LockCurrentPose && (State == CatState.Sleep || State == CatState.Lounge
                || State == CatState.Loaf || State == CatState.Sit
                || State == CatState.Stand || State == CatState.Groom))
            {
                return false;
            }
            return (Environment.TickCount - _stateEndTick) >= 0;
        }

        private void UpdateParticles()
        {
            for (int i = 0; i < _particles.Length; i++)
            {
                if (!_particles[i].Active) continue;
                _particles[i].Life++;
                _particles[i].Y += _particles[i].Vy;
                if (_particles[i].Kind != ParticleKind.Exclaim)
                    _particles[i].X += (float)Math.Sin(_particles[i].Phase + _particles[i].Life * 0.45f) * (0.4f * _scale);
                if (_particles[i].Life >= _particles[i].MaxLife || _particles[i].Y < -8 * _scale)
                    _particles[i].Active = false;
            }
        }

        private void ProcessCursorInteraction()
        {
            Point mp = Cursor.Position;
            int moveDist = Math.Abs(mp.X - _lastCursorPos.X) + Math.Abs(mp.Y - _lastCursorPos.Y);
            _lastCursorPos = mp;

            if (!_settings.MouseInteractive && !_settings.ChaseCursor) return;
            if (State == CatState.Dragged || State == CatState.Falling || State == CatState.JumpToCursor) return;

            if (_petCooldownTicks > 0) _petCooldownTicks--;
            if (_chaseCooldownTicks > 0) _chaseCooldownTicks--;
            if (_startleCooldownTicks > 0) _startleCooldownTicks--;

            int catLeft = (int)PosX + _scale * 4;
            int catRight = (int)PosX + _winW - _scale * 4;
            int catTop = (int)PosY + _particleHeadroom + _scale * 4;
            int catBottom = (int)PosY + _winH;
            int catCenterX = (int)PosX + _winW / 2;
            int catCenterY = (int)PosY + _particleHeadroom + (_winH - _particleHeadroom) / 2;

            bool cursorOverCat = (mp.X >= catLeft && mp.X <= catRight && mp.Y >= catTop && mp.Y <= catBottom);
            int dxToCat = mp.X - catCenterX;
            int dyToCat = catCenterY - mp.Y;

            // Hover-rubbing petting & fast-swipe startle
            if (cursorOverCat && _settings.MouseInteractive)
            {
                if (moveDist > 45 && _startleCooldownTicks == 0
                    && State != CatState.Happy && State != CatState.Sleep
                    && !LockCurrentPose && !_manualPoseActive)
                {
                    _startleCooldownTicks = 45;
                    _velY = -4.2f * (_scale / 3.0f);
                    EnterState(CatState.Startled, false);
                    SpawnParticle(ParticleKind.Exclaim);
                    return;
                }
                if (moveDist >= 3 && moveDist <= 42 && _petCooldownTicks == 0
                    && !LockCurrentPose && !(_manualPoseActive && State == CatState.Sleep))
                {
                    _petRubScore += Math.Min(moveDist, 14);
                    if (_petRubScore >= 26)
                    {
                        _petRubScore = 0;
                        PetCat();
                        return;
                    }
                }
            }
            else if (_petRubScore > 0)
            {
                _petRubScore = Math.Max(0, _petRubScore - 4);
            }

            // Always-chase cursor OR playful lure near taskbar
            bool allowLure = !LockCurrentPose
                && !(_manualPoseActive && (State == CatState.Sleep || State == CatState.Lounge || State == CatState.Loaf));
            bool cursorNearBottom = (mp.Y >= _workArea.Bottom - 200 && mp.Y <= _screenBounds.Bottom);

            if (_settings.ChaseCursor && !LockCurrentPose)
            {
                if (Math.Abs(dxToCat) > _winW * 0.55f && State != CatState.ChaseMouse && State != CatState.Happy)
                {
                    EnterState(CatState.ChaseMouse, false);
                    return;
                }
            }
            else if (_settings.MouseInteractive && allowLure && cursorNearBottom && !cursorOverCat)
            {
                bool resting = (State == CatState.Sleep || State == CatState.Lounge || State == CatState.Loaf);
                if (Math.Abs(dxToCat) > _winW * 0.5f && Math.Abs(dxToCat) < 380 && moveDist >= 6 && _chaseCooldownTicks == 0)
                {
                    _cursorLureTicks++;
                    if (_cursorLureTicks >= 4 && State != CatState.ChaseMouse && State != CatState.Happy && !resting)
                    {
                        _cursorLureTicks = 0;
                        _chaseCooldownTicks = 80;
                        FacingLeft = (dxToCat < 0);
                        EnterState(CatState.ChaseMouse, false);
                        SpawnParticle(ParticleKind.Exclaim);
                        return;
                    }
                }
                else if (Math.Abs(dxToCat) <= _winW * 0.65f && dyToCat > -10 && dyToCat < 90 && moveDist >= 5
                         && State != CatState.PawBat && State != CatState.Happy && !resting && _chaseCooldownTicks == 0)
                {
                    _chaseCooldownTicks = 45;
                    FacingLeft = (dxToCat < 0);
                    EnterState(CatState.PawBat, false);
                    return;
                }
            }
            else
            {
                _cursorLureTicks = 0;
            }

            // Head-turn & gaze tracking when cursor is nearby
            if (_settings.MouseInteractive && moveDist > 2 && Math.Abs(dxToCat) < 280 && dyToCat > -30 && dyToCat < 260)
            {
                if (State == CatState.Sit || State == CatState.Stand)
                {
                    if (Math.Abs(dxToCat) > _winW * 0.45f)
                        FacingLeft = (dxToCat < 0);

                    if (dyToCat > 35 && Math.Abs(dxToCat) < _winW * 1.1f)
                        CurrentFrame = (State == CatState.Sit) ? "sit_look_up" : "stand_look_up";
                    else if (Math.Abs(dxToCat) < _winW * 0.7f)
                        CurrentFrame = (State == CatState.Sit) ? "sit_look_front" : "stand_look_front";
                    else
                        CurrentFrame = (State == CatState.Sit) ? "sit_0" : "stand_turn_half";
                }
                else if (State == CatState.Loaf && Math.Abs(dxToCat) < 200)
                {
                    CurrentFrame = "loaf_0";
                }
            }
        }

        private bool IsCursorNearAbove()
        {
            Point mp = Cursor.Position;
            int cx = (int)PosX + _winW / 2;
            int cy = (int)PosY + _winH / 2;
            return Math.Abs(mp.X - cx) < _winW * 1.8 && (cy - mp.Y) > 10 && (cy - mp.Y) < 240;
        }

        private void PickNextBehavior()
        {
            int roll = _rng.Next(100);
            if (State == CatState.Walk || State == CatState.ChaseMouse)
            {
                if (roll < 18) EnterState(CatState.Stand, false);
                else if (roll < 48) EnterState(CatState.Sit, false);
                else if (roll < 70) EnterState(CatState.Loaf, false);
                else if (roll < 82) EnterState(CatState.Lounge, false);
                else if (roll < 90) EnterState(CatState.Groom, false);
                else EnterState(CatState.Sleep, false);
            }
            else if (State == CatState.Stand)
            {
                if (roll < 38)
                {
                    if (_rng.Next(100) < 40) FacingLeft = !FacingLeft;
                    EnterState(CatState.Walk, false);
                }
                else if (roll < 68) EnterState(CatState.Sit, false);
                else if (roll < 88) EnterState(CatState.Loaf, false);
                else EnterState(CatState.Lounge, false);
            }
            else
            {
                if (roll < 40)
                {
                    if (_rng.Next(100) < 45) FacingLeft = !FacingLeft;
                    EnterState(CatState.Walk, false);
                }
                else if (roll < 52) EnterState(CatState.Stand, false);
                else if (roll < 68) EnterState(CatState.Sit, false);
                else if (roll < 82) EnterState(CatState.Loaf, false);
                else if (roll < 91) EnterState(CatState.Lounge, false);
                else if (roll < 96) EnterState(CatState.Groom, false);
                else EnterState(CatState.Sleep, false);
            }
        }

        private void StepWalk()
        {
            float pxPerTick = (_settings.SpeedMode == 0 ? 1.15f : (_settings.SpeedMode == 2 ? 2.15f : 1.6f)) * (_scale / 3.0f);
            PosX += FacingLeft ? -pxPerTick : pxPerTick;

            float minX = _workArea.Left + 4;
            float maxX = _workArea.Right - _winW - 4;
            if (PosX <= minX)
            {
                PosX = minX;
                FacingLeft = false;
                if (_rng.Next(100) < 45) { EnterState(CatState.Stand, false); return; }
            }
            else if (PosX >= maxX)
            {
                PosX = maxX;
                FacingLeft = true;
                if (_rng.Next(100) < 45) { EnterState(CatState.Stand, false); return; }
            }

            if (_animTick % 4 == 0)
            {
                _walkSubStep = (_walkSubStep + 1) % 4;
                int remainMs = _stateEndTick - Environment.TickCount;
                bool glanceAtUser = (remainMs > 1200 && remainMs < 2800) || IsCursorNearAbove();
                CurrentFrame = (glanceAtUser && (_walkSubStep == 0 || _walkSubStep == 1))
                    ? ((_walkSubStep == 0) ? "walk_look_0" : "walk_look_1")
                    : ("walk_" + _walkSubStep);
            }

            if (IsStateExpired()) PickNextBehavior();
        }

        private void StepChaseMouse()
        {
            Point mp = Cursor.Position;
            int dx = mp.X - ((int)PosX + _winW / 2);

            if (Math.Abs(dx) <= _winW * 0.42f)
            {
                FacingLeft = (dx < 0);
                if (mp.Y >= _workArea.Bottom - 220)
                    EnterState(CatState.PawBat, false);
                else
                {
                    EnterState(CatState.Sit, false);
                    CurrentFrame = "sit_look_up";
                }
                return;
            }

            FacingLeft = (dx < 0);
            PosX += (FacingLeft ? -2.6f : 2.6f) * (_scale / 3.0f);
            ClampPosX();

            if (_animTick % 3 == 0)
            {
                _walkSubStep = (_walkSubStep + 1) % 4;
                CurrentFrame = "walk_" + _walkSubStep;
            }

            if (IsStateExpired() && !_settings.ChaseCursor)
                EnterState(CatState.Sit, false);
        }

        private void StepJumpToCursor()
        {
            float ground = GetGroundY();
            float gravity = 0.72f * (_scale / 3.0f);

            if (PosY < ground || _velY < 0f)
            {
                PosX += _velX;
                PosY += _velY;
                _velY += gravity;
                _velX *= 0.96f;
                ClampPosX();

                if (PosY >= ground && _velY > 0f)
                {
                    PosY = ground;
                    _velX = 0f;
                    _velY = 0f;
                }

                CurrentFrame = (_velY < 3.0f) ? "rear_1" : "rear_0";
            }
            else
            {
                PosY = ground;
                CurrentFrame = ((_animTick / 4) % 2 == 0) ? "rear_0" : "rear_1";
                _rearLandWaveTicks--;
                if (_rearLandWaveTicks <= 0)
                {
                    EnterState(CatState.Sit, false);
                    CurrentFrame = "sit_look_up";
                }
            }
        }

        private void StepPawBat()
        {
            CurrentFrame = (_animTick % 2 == 0) ? "bat_0" : "bat_1";
            if (IsStateExpired())
            {
                EnterState(CatState.Sit, false);
                CurrentFrame = "sit_look_up";
            }
        }

        private void StepStartled()
        {
            CurrentFrame = "stand_surprised";
            _velY += 0.65f * (_scale / 3.0f);
            PosY += _velY;
            float ground = GetGroundY();
            if (PosY >= ground) { PosY = ground; _velY = 0f; }

            if (IsStateExpired())
            {
                PosY = ground;
                EnterState(CatState.Stand, false);
                CurrentFrame = "stand_look_front";
            }
        }

        private void StepStand()
        {
            if (_animTick % 4 != 0) return;
            _standPhase++;
            if (_standPhase == 1) CurrentFrame = "stand_turn_half";
            else if (_standPhase == 2) CurrentFrame = "stand_look_front";
            else if (_standPhase % 5 == 0) CurrentFrame = "stand_look_blink";
            else if (_standPhase > 2) CurrentFrame = IsCursorNearAbove() ? "stand_look_up" : "stand_look_front";

            if (IsStateExpired()) PickNextBehavior();
        }

        private void StepSit()
        {
            if (_animTick % 4 != 0) return;

            if (IsCursorNearAbove() && _rng.Next(100) < 40)
            {
                CurrentFrame = "sit_look_up";
            }
            else if (_animTick % 16 == 0)
            {
                int r = _rng.Next(100);
                if (r < 20) CurrentFrame = "sit_0";
                else if (r < 36) CurrentFrame = "sit_1";
                else if (r < 62) CurrentFrame = "sit_look_front";
                else if (r < 74) CurrentFrame = "sit_blink";
                else if (r < 87) CurrentFrame = "sit_squint";
                else CurrentFrame = "sit_look_back";
            }

            if (IsStateExpired()) PickNextBehavior();
        }

        private void StepLoaf()
        {
            if (_animTick % 5 != 0) return;
            int cycle = (_animTick / 5) % 10;
            if (cycle < 3) CurrentFrame = "loaf_0";
            else if (cycle < 6) CurrentFrame = "loaf_1";
            else CurrentFrame = "loaf_2";

            if (IsStateExpired()) PickNextBehavior();
        }

        private void StepLounge()
        {
            if (_animTick % 6 != 0) return;
            CurrentFrame = ((_animTick / 12) % 2 == 0) ? "lounge_0" : "lounge_1";
            if (IsStateExpired()) PickNextBehavior();
        }

        private void StepSleep()
        {
            bool hasParticles = HasActiveParticles();
            int breathPeriod = hasParticles ? 9 : 3;
            CurrentFrame = ((_animTick / breathPeriod) % 2 == 0) ? "sleep_0" : "sleep_1";

            _sleepZCooldown--;
            if (_sleepZCooldown <= 0)
            {
                SpawnParticle(ParticleKind.Zzz);
                _sleepZCooldown = hasParticles ? 20 : 6;
            }

            if (IsStateExpired()) PickNextBehavior();
        }

        private void StepGroom()
        {
            CurrentFrame = (_animTick % 2 == 0) ? "groom_0" : "groom_1";
            if (IsStateExpired()) PickNextBehavior();
        }

        private void StepHappy()
        {
            CurrentFrame = (_animTick % 2 == 0) ? "happy_0" : "happy_1";
            if (_animTick == 5) SpawnParticle(ParticleKind.Heart);
            if (IsStateExpired()) EnterState(CatState.Sit, false);
        }

        private void StepFalling()
        {
            _velY += 1.6f * (_scale / 3.0f);
            if (_velY > 18f) _velY = 18f;
            PosY += _velY;
            float ground = GetGroundY();
            if (PosY >= ground)
            {
                PosY = ground;
                _velY = 0f;
                EnterState(CatState.Sit, false);
                CurrentFrame = "sit_look_front";
            }
        }
    }
}
