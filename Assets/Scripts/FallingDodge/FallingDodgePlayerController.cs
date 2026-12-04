using Core.Input;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using Utils;

namespace FallingDodge
{
    public class FallingDodgePlayerController : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 6f;
        [SerializeField] private float minX = -2.8f;
        [SerializeField] private float maxX = 2.8f;
        [SerializeField] private bool allowKeyboardInEditor = true;

        [Header("공중 부유 연출 (스프라이트만 위아래로 흔듦, 콜라이더는 고정)")]
        [SerializeField, Min(0f)] private float hoverAmplitude = 0.12f; // 위아래 이동 폭 (스프라이트 로컬 좌표 기준)
        [SerializeField, Min(0.1f)] private float hoverPeriod = 1.6f;   // 한 번 오르내리는 데 걸리는 시간(초)

        [Header("이동 방향 기울기 연출 (스테이지 4 갤러그와 동일한 방식, 스프라이트만 회전)")]
        [SerializeField, Min(0f)] private float tiltAngle = 10f;         // 최대 기울기 각도(도)
        [SerializeField, Min(0.01f)] private float tiltSmoothTime = 0.1f; // 목표 각도까지 따라가는 시간(초)

        public bool IsAnimating { get; private set; }

        private bool _canMove;
        private SpriteRenderer _spriteRenderer;
        private Rigidbody2D _rigidbody2D;
        private Collider2D _collider2D;
        private Vector3 _initialPosition;
        private Quaternion _initialRotation;
        private Vector3 _initialScale;
        private RigidbodyType2D _initialBodyType;
        private float _initialGravityScale;
        private float _keyboardDirection;
        private int _activeTouchId = -1;
        private float _touchDirection;
        private bool _isFacingLeft;
        private float _moveSpeedMultiplier = 1f;
        private Transform _hoverVisual;
        private Vector3 _hoverVisualBaseLocalPosition;
        private Quaternion _hoverVisualBaseLocalRotation;
        private float _hoverTime;
        private float _tiltZ;
        private float _tiltZVelocity;

        private void Awake()
        {
            _canMove = true;
            _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            // 스프라이트가 자식일 때만 부유 연출 적용 (루트를 흔들면 콜라이더·이동·등장/사망 트윈과 충돌)
            if (_spriteRenderer != null && _spriteRenderer.transform != transform)
            {
                _hoverVisual = _spriteRenderer.transform;
                _hoverVisualBaseLocalPosition = _hoverVisual.localPosition;
                _hoverVisualBaseLocalRotation = _hoverVisual.localRotation;
            }
            _rigidbody2D = GetComponent<Rigidbody2D>();
            _collider2D = GetComponent<Collider2D>();
            _initialPosition = transform.position;
            _initialRotation = transform.rotation;
            _initialScale = transform.localScale;

            if (_rigidbody2D != null)
            {
                _initialBodyType = _rigidbody2D.bodyType;
                _initialGravityScale = _rigidbody2D.gravityScale;
            }
        }

        private void OnEnable()
        {
            _canMove = true;
            _keyboardDirection = 0f;
            ResetTouchDirection();
        }

        public void ResetState(System.Action onComplete = null)
        {
            _canMove = false;
            _keyboardDirection = 0f;
            _moveSpeedMultiplier = 1f;
            ResetTouchDirection();
            transform.DOKill();
            transform.position = _initialPosition + Vector3.down * 6f;
            transform.rotation = _initialRotation;
            transform.localScale = _initialScale;
            ResetHover();

            if (_rigidbody2D != null)
            {
                _rigidbody2D.linearVelocity = Vector2.zero;
                _rigidbody2D.angularVelocity = 0f;
                _rigidbody2D.bodyType = RigidbodyType2D.Kinematic;
                _rigidbody2D.gravityScale = 0f;
                _rigidbody2D.simulated = true;
            }

            if (_collider2D != null)
            {
                _collider2D.enabled = false;
            }

            IsAnimating = true;
            transform
                .DOMove(_initialPosition, 0.8f)
                .SetDelay(1.0f)
                .SetEase(Ease.OutBack)
                .OnComplete(() =>
                {
                    IsAnimating = false;
                    _canMove = true;

                    if (_rigidbody2D != null)
                    {
                        _rigidbody2D.bodyType = _initialBodyType;
                        _rigidbody2D.gravityScale = _initialGravityScale;
                    }

                    if (_collider2D != null)
                    {
                        _collider2D.enabled = true;
                    }

                    onComplete?.Invoke();
                });
        }

        public void StopMovement()
        {
            _canMove = false;
        }

        public void StartMovement()
        {
            _canMove = true;
        }

        public void SetMoveSpeedMultiplier(float multiplier)
        {
            _moveSpeedMultiplier = Mathf.Max(1f, multiplier);
        }

        private void Update()
        {
            if (GameSceneManager.Instance != null &&
                (GameSceneManager.Instance.IsPaused || GameSceneManager.Instance.IsGameOver))
            {
                return; // 일시정지/게임오버 중에는 부유 연출도 그 자리에서 멈춤
            }

            // 등장 연출·시작 대기 중에도 떠 있는 느낌을 주기 위해 이동 가능 여부와 무관하게 적용
            UpdateHover();

            float direction = _canMove ? ReadHorizontalDirection() : 0f;
            UpdateTilt(direction); // 멈추거나 이동 불가 상태면 0도로 부드럽게 복귀

            if (!_canMove || Mathf.Approximately(direction, 0f))
            {
                return;
            }

            Vector3 position = transform.position;
            position.x += direction * moveSpeed * _moveSpeedMultiplier * Time.deltaTime;
            position.x = Mathf.Clamp(position.x, minX, maxX);
            SpriteFlip(direction);
            transform.position = position;
        }

        private void UpdateHover()
        {
            if (_hoverVisual == null || hoverAmplitude <= 0f)
            {
                return;
            }

            _hoverTime += Time.deltaTime;
            float offsetY = Mathf.Sin(_hoverTime * (2f * Mathf.PI / hoverPeriod)) * hoverAmplitude;
            _hoverVisual.localPosition = _hoverVisualBaseLocalPosition + Vector3.up * offsetY;
        }

        private void UpdateTilt(float direction)
        {
            if (_hoverVisual == null)
            {
                return;
            }

            // 오른쪽 이동 시 시계 방향(-Z), 왼쪽 이동 시 반시계 방향(+Z)으로 기울어짐
            float targetTilt = -direction * tiltAngle;
            _tiltZ = Mathf.SmoothDamp(_tiltZ, targetTilt, ref _tiltZVelocity, tiltSmoothTime);
            _hoverVisual.localRotation = _hoverVisualBaseLocalRotation * Quaternion.Euler(0f, 0f, _tiltZ);
        }

        private void ResetHover()
        {
            _hoverTime = 0f;
            _tiltZ = 0f;
            _tiltZVelocity = 0f;
            if (_hoverVisual != null)
            {
                _hoverVisual.localPosition = _hoverVisualBaseLocalPosition;
                _hoverVisual.localRotation = _hoverVisualBaseLocalRotation;
            }
        }

        private void SpriteFlip(float direction)
        {
            bool shouldFlip = direction < 0f;
            if (_isFacingLeft == shouldFlip) return; // 변화 없으면 스킵

            _isFacingLeft = shouldFlip;
            _spriteRenderer.flipX = shouldFlip;

            Vector2 offset = _collider2D.offset;
            offset.x = -offset.x; // 그냥 반전
            _collider2D.offset = offset;
        }

        private float ReadHorizontalDirection()
        {
            if (allowKeyboardInEditor && Keyboard.current != null)
            {
                float keyboardDirection = ReadKeyboardDirection();
                if (!Mathf.Approximately(keyboardDirection, 0f))
                {
                    return keyboardDirection;
                }
            }

            float touchDirection = ReadTouchDirection();
            if (!Mathf.Approximately(touchDirection, 0f))
            {
                return touchDirection;
            }

            if (UnifiedInputManager.Instance == null || !UnifiedInputManager.Instance.IsPressing)
            {
                return 0f;
            }

            return UnifiedInputManager.Instance.PointerPosition.x < Screen.width * 0.5f ? -1f : 1f;
        }

        private float ReadKeyboardDirection()
        {
            Keyboard keyboard = Keyboard.current;
            bool isLeftPressed = keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed;
            bool isRightPressed = keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed;
            bool wasLeftPressedThisFrame = keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame;
            bool wasRightPressedThisFrame = keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame;

            if (wasLeftPressedThisFrame && !wasRightPressedThisFrame)
            {
                _keyboardDirection = -1f;
            }
            else if (wasRightPressedThisFrame && !wasLeftPressedThisFrame)
            {
                _keyboardDirection = 1f;
            }

            if (!isLeftPressed && !isRightPressed)
            {
                _keyboardDirection = 0f;
            }
            else if (_keyboardDirection < 0f && !isLeftPressed)
            {
                _keyboardDirection = isRightPressed ? 1f : 0f;
            }
            else if (_keyboardDirection > 0f && !isRightPressed)
            {
                _keyboardDirection = isLeftPressed ? -1f : 0f;
            }
            else if (Mathf.Approximately(_keyboardDirection, 0f))
            {
                _keyboardDirection = isRightPressed ? 1f : -1f;
            }

            return _keyboardDirection;
        }

        private float ReadTouchDirection()
        {
            Touchscreen touchscreen = Touchscreen.current;
            if (touchscreen == null)
            {
                ResetTouchDirection();
                return 0f;
            }

            foreach (TouchControl touch in touchscreen.touches)
            {
                if (touch.press.wasPressedThisFrame)
                {
                    _activeTouchId = touch.touchId.ReadValue();
                    _touchDirection = GetDirectionFromScreenX(touch.position.ReadValue().x);
                }
            }

            if (_activeTouchId == -1)
            {
                return 0f;
            }

            foreach (TouchControl touch in touchscreen.touches)
            {
                if (touch.touchId.ReadValue() != _activeTouchId)
                {
                    continue;
                }

                if (touch.press.isPressed)
                {
                    _touchDirection = GetDirectionFromScreenX(touch.position.ReadValue().x);
                    return _touchDirection;
                }

                ResetTouchDirection();
                return 0f;
            }

            ResetTouchDirection();
            return 0f;
        }

        private float GetDirectionFromScreenX(float screenX)
        {
            return screenX < Screen.width * 0.5f ? -1f : 1f;
        }

        private void ResetTouchDirection()
        {
            _activeTouchId = -1;
            _touchDirection = 0f;
        }
    }
}
