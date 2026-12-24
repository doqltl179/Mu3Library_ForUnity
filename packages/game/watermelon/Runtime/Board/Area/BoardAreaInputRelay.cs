using System;
using Mu3Library.Game.WatermelonGame.Helpers;
using UnityEngine;

namespace Mu3Library.Game.WatermelonGame.Board.Area
{
    /// <summary>
    /// Forwards the raw touches of an <see cref="InputHandler"/> as board touches.
    /// <br/> A drag only starts inside the board area. Moves are reported while they remain inside,
    /// <br/> while the end, or the cancel of a drag taken away before it was released, is always reported.
    /// <br/> A touch that began elsewhere is never reported, so the board never reacts to it.
    /// </summary>
    public sealed class BoardAreaInputRelay
    {
        private readonly InputHandler _inputHandler;
        private readonly Func<Vector2, bool> _isInsideArea;

        private bool _isListening;

        private bool _isDragging;
        public bool IsDragging => _isDragging;

        /// <summary>
        /// The screen position the running drag was last reported at, by its start or by a move inside the area.
        /// <br/> It means nothing while <see cref="IsDragging"/> is false.
        /// </summary>
        internal Vector2 DragPosition { get; private set; }

        public event Action<Vector2> TouchBegan;
        public event Action<Vector2> TouchMoved;
        public event Action<Vector2> TouchEnded;
        public event Action<Vector2> TouchCanceled;

        /// <param name="inputHandler">The handler producing the raw touches.</param>
        /// <param name="isInsideArea">Tells whether a screen position lies inside the board area.</param>
        public BoardAreaInputRelay(InputHandler inputHandler, Func<Vector2, bool> isInsideArea)
        {
            _inputHandler = inputHandler;
            _isInsideArea = isInsideArea;
        }

        public void Enable()
        {
            if (_isListening || _inputHandler == null)
            {
                return;
            }

            _inputHandler.OnTouchBegan.AddListener(OnTouchBeganEvent);
            _inputHandler.OnTouchMoved.AddListener(OnTouchMovedEvent);
            _inputHandler.OnTouchEnded.AddListener(OnTouchEndedEvent);
            _inputHandler.OnTouchCanceled.AddListener(OnTouchCanceledEvent);

            _isListening = true;
        }

        public void Disable()
        {
            if (!_isListening || _inputHandler == null)
            {
                return;
            }

            _inputHandler.OnTouchBegan.RemoveListener(OnTouchBeganEvent);
            _inputHandler.OnTouchMoved.RemoveListener(OnTouchMovedEvent);
            _inputHandler.OnTouchEnded.RemoveListener(OnTouchEndedEvent);
            _inputHandler.OnTouchCanceled.RemoveListener(OnTouchCanceledEvent);

            _isListening = false;

            // The end of this drag is never delivered, so it must not block the next one.
            _isDragging = false;
        }

        private void OnTouchBeganEvent(Vector2 screenPos)
        {
            if (_isDragging || !IsInsideArea(screenPos))
            {
                return;
            }

            _isDragging = true;
            DragPosition = screenPos;

            TouchBegan?.Invoke(screenPos);
        }

        private void OnTouchMovedEvent(Vector2 screenPos)
        {
            if (!_isDragging || !IsInsideArea(screenPos))
            {
                return;
            }

            DragPosition = screenPos;

            TouchMoved?.Invoke(screenPos);
        }

        private void OnTouchEndedEvent(Vector2 screenPos)
        {
            if (!_isDragging)
            {
                return;
            }

            _isDragging = false;

            TouchEnded?.Invoke(screenPos);
        }

        private void OnTouchCanceledEvent(Vector2 screenPos)
        {
            if (!_isDragging)
            {
                return;
            }

            _isDragging = false;

            TouchCanceled?.Invoke(screenPos);
        }

        private bool IsInsideArea(Vector2 screenPos)
            => _isInsideArea == null || _isInsideArea(screenPos);
    }
}
