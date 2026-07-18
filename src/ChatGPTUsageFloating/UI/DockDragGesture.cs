using System;
using System.Drawing;
using ChatGPTUsageFloating.Platform;

namespace ChatGPTUsageFloating.UI
{
    public sealed class DockDragUpdate
    {
        internal DockDragUpdate(int alongDistance, int inwardDistance, bool shouldUnlock)
        {
            AlongDistance = alongDistance;
            InwardDistance = inwardDistance;
            ShouldUnlock = shouldUnlock;
        }

        public int AlongDistance { get; private set; }

        public int InwardDistance { get; private set; }

        public bool ShouldUnlock { get; private set; }
    }

    public sealed class DockDragGesture
    {
        private const double UnlockDistanceLogical = 44d;
        private const double UnlockVelocityLogical = 420d;
        private const double UnlockAccelerationLogical = 2400d;

        private readonly DockEdge _edge;
        private readonly Point _startPoint;
        private readonly double _scale;
        private Point _lastPoint;
        private long _lastTimestamp;
        private double _lastInwardVelocity;
        private double _maximumDistanceSquared;
        private int _sampleCount;

        public DockDragGesture(
            DockEdge edge,
            Point startPoint,
            long startTimestampMilliseconds,
            double dpiScale)
        {
            if (edge == DockEdge.None)
                throw new ArgumentException("A dock edge is required.", "edge");

            _edge = edge;
            _startPoint = startPoint;
            _lastPoint = startPoint;
            _lastTimestamp = startTimestampMilliseconds;
            _scale = dpiScale > 0d ? dpiScale : 1d;
        }

        public DockDragUpdate Update(Point pointer, long timestampMilliseconds)
        {
            TrackMaximumDistance(pointer);
            var alongDistance = AlongDistance(_startPoint, pointer);
            var inwardDistance = InwardDistance(_startPoint, pointer);
            if (timestampMilliseconds <= _lastTimestamp)
                return new DockDragUpdate(alongDistance, inwardDistance, false);

            var elapsedSeconds = (timestampMilliseconds - _lastTimestamp) / 1000d;
            var inwardStep = InwardDistance(_lastPoint, pointer);
            var inwardVelocity = inwardStep / elapsedSeconds;
            var inwardAcceleration = (inwardVelocity - _lastInwardVelocity) / elapsedSeconds;
            _sampleCount++;

            var shouldUnlock = _sampleCount >= 2 &&
                               inwardDistance >= UnlockDistanceLogical * _scale &&
                               inwardStep > 0 &&
                               inwardVelocity >= UnlockVelocityLogical * _scale &&
                               inwardAcceleration >= UnlockAccelerationLogical * _scale;

            _lastPoint = pointer;
            _lastTimestamp = timestampMilliseconds;
            _lastInwardVelocity = inwardVelocity;
            return new DockDragUpdate(alongDistance, inwardDistance, shouldUnlock);
        }

        public bool IsClick(Point pointer, int thresholdPixels)
        {
            TrackMaximumDistance(pointer);
            var safeThreshold = Math.Max(0, thresholdPixels);
            return _maximumDistanceSquared < safeThreshold * (double)safeThreshold;
        }

        private void TrackMaximumDistance(Point pointer)
        {
            var deltaX = pointer.X - _startPoint.X;
            var deltaY = pointer.Y - _startPoint.Y;
            var distanceSquared = (deltaX * (double)deltaX) + (deltaY * (double)deltaY);
            _maximumDistanceSquared = Math.Max(_maximumDistanceSquared, distanceSquared);
        }

        private int AlongDistance(Point from, Point to)
        {
            return _edge == DockEdge.Left || _edge == DockEdge.Right
                ? to.Y - from.Y
                : to.X - from.X;
        }

        private int InwardDistance(Point from, Point to)
        {
            switch (_edge)
            {
                case DockEdge.Left:
                    return to.X - from.X;
                case DockEdge.Right:
                    return from.X - to.X;
                case DockEdge.Top:
                    return to.Y - from.Y;
                case DockEdge.Bottom:
                    return from.Y - to.Y;
                default:
                    return 0;
            }
        }
    }
}
