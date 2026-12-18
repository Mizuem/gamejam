using UnityEngine;

namespace UIGame
{
    /// <summary>
    /// The player figure: the web version's three hand-drawn frames, tinted with the world's pencil colour.
    /// Logic lives in grid cells; this only animates: the frame loop, a short eased slide between cells,
    /// idle breathing, the tilt "pulse" after a step (from player.js) and a bump into walls.
    /// </summary>
    public class PlayerAvatar : MonoBehaviour
    {
        [Tooltip("Child that receives bob / squash / tilt / flip.")]
        public Transform visual;
        public SpriteRenderer body;
        [Tooltip("The original player1..3 frames, played in a loop.")]
        public Sprite[] frames;
        public float frameDuration = 0.15f;

        public float moveDuration = 0.09f;
        public float pulseDuration = 0.22f;
        public float pulseScale = 0.08f;
        [Tooltip("Radians, as in the web version.")]
        public float pulseRotate = 0.12f;

        public Vector2Int Cell { get; private set; }
        public bool FacingLeft { get; set; }

        private Vector3 _from, _to;
        private float _moveT = 1f;
        private float _pulseT = 1f;
        private Vector3 _bumpDir;
        private float _bumpT = 1f;
        private float _alpha = 1f;
        private Color _bodyColor = Color.white;
        private int _frame;
        private float _frameTime;

        public Vector3 WorldPosition => transform.position;
        public Vector3 FeetPosition => transform.position + new Vector3(0f, -0.95f, 0f);

        public void Place(Vector2Int cell)
        {
            Cell = cell;
            _to = _from = CellToWorld(cell);
            transform.position = _to;
            _moveT = 1f;
            _bumpT = 1f;
        }

        public void MoveTo(Vector2Int cell)
        {
            Cell = cell;
            _from = transform.position;
            _to = CellToWorld(cell);
            _moveT = 0f;
            _pulseT = 0f;
            _bumpT = 1f;
        }

        public void Bump(Vector2Int direction)
        {
            _bumpDir = new Vector3(direction.x, -direction.y, 0f);
            _bumpT = 0f;
        }

        public void SetColor(Color bodyColor)
        {
            _bodyColor = bodyColor;
            ApplyColors();
        }

        public void SetAlpha(float alpha)
        {
            _alpha = alpha;
            ApplyColors();
        }

        private void ApplyColors()
        {
            body.color = WithAlpha(_bodyColor, _alpha);
        }

        private static Color WithAlpha(Color c, float a)
        {
            c.a *= a;
            return c;
        }

        private static Vector3 CellToWorld(Vector2Int top) => GameGrid.ToWorld(GameGrid.PlayerRect(top));

        private void Update()
        {
            float dt = Time.deltaTime;

            // the original's frame loop
            if (frames != null && frames.Length > 0)
            {
                _frameTime += dt;
                if (_frameTime >= frameDuration)
                {
                    _frameTime = 0f;
                    _frame = (_frame + 1) % frames.Length;
                    body.sprite = frames[_frame];
                }
            }

            // slide between cells (ease-out cubic)
            if (_moveT < 1f)
            {
                _moveT = Mathf.Min(1f, _moveT + dt / moveDuration);
                float e = 1f - Mathf.Pow(1f - _moveT, 3f);
                transform.position = Vector3.LerpUnclamped(_from, _to, e);
            }

            // bump: lean into the wall and spring back
            Vector3 offset = Vector3.zero;
            if (_bumpT < 1f)
            {
                _bumpT = Mathf.Min(1f, _bumpT + dt / 0.16f);
                offset = _bumpDir * (Mathf.Sin(_bumpT * Mathf.PI) * 0.18f);
            }

            // step pulse: scale + tilt
            float scale = 1f, angle = 0f;
            if (_pulseT < 1f)
            {
                _pulseT = Mathf.Min(1f, _pulseT + dt / pulseDuration);
                float s = Mathf.Sin(Mathf.PI * _pulseT);
                scale = 1f + pulseScale * s;
                angle = pulseRotate * s * (FacingLeft ? -1f : 1f);
            }

            // idle breathing
            float breathe = Mathf.Sin(Time.time * 2.2f);
            float squashY = 1f + 0.025f * breathe;
            float squashX = 1f - 0.02f * breathe;

            visual.localPosition = offset + new Vector3(0f, 0.03f * breathe, 0f);
            visual.localScale = new Vector3(squashX * scale * (FacingLeft ? -1f : 1f), squashY * scale, 1f);
            visual.localRotation = Quaternion.Euler(0f, 0f, -angle * Mathf.Rad2Deg);
        }
    }
}
