// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Spellbound.Core.Viewpoints {
    public sealed class ViewpointRegistry {
        public const int DefaultCapacity = 4;

        private Viewpoint[] _viewpoints;
        private int _count;
        private uint _lastIssued;

        public ViewpointRegistry() : this(DefaultCapacity) { }

        public ViewpointRegistry(int capacity) {
            if (capacity < 0) {
                throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "Capacity cannot be negative.");
            }

            _viewpoints = new Viewpoint[capacity];
        }

        public event ViewpointHandler Added;
        public event ViewpointHandler Removed;
        public event ViewpointHandler Moved;

        public int Count => _count;

        public ReadOnlySpan<Viewpoint> All => new ReadOnlySpan<Viewpoint>(_viewpoints, 0, _count);

        public ViewpointId Add(Vector3 position, float collisionRadius, float detailRadius) {
            RequirePosition(position);
            RequireRadius(collisionRadius, nameof(collisionRadius));
            RequireRadius(detailRadius, nameof(detailRadius));

            if (_lastIssued == uint.MaxValue) {
                throw new InvalidOperationException("The registry has issued every viewpoint id it can.");
            }

            if (_count == _viewpoints.Length) {
                Array.Resize(ref _viewpoints, Math.Max(DefaultCapacity, _viewpoints.Length * 2));
            }

            var added = new Viewpoint(new ViewpointId(++_lastIssued), position, collisionRadius, detailRadius);
            _viewpoints[_count] = added;
            _count++;
            Added?.Invoke(in added);
            return added.Id;
        }

        public bool Move(ViewpointId id, Vector3 position) {
            RequirePosition(position);
            var index = IndexOf(id);

            if (index < 0) {
                return false;
            }

            var moved = _viewpoints[index].At(position);
            _viewpoints[index] = moved;
            Moved?.Invoke(in moved);
            return true;
        }

        public bool Update(ViewpointId id, Vector3 position, float collisionRadius, float detailRadius) {
            RequirePosition(position);
            RequireRadius(collisionRadius, nameof(collisionRadius));
            RequireRadius(detailRadius, nameof(detailRadius));
            var index = IndexOf(id);

            if (index < 0) {
                return false;
            }

            var updated = new Viewpoint(id, position, collisionRadius, detailRadius);
            _viewpoints[index] = updated;
            Moved?.Invoke(in updated);
            return true;
        }

        public bool Remove(ViewpointId id) {
            var index = IndexOf(id);

            if (index < 0) {
                return false;
            }

            var removed = _viewpoints[index];
            var last = _count - 1;
            _viewpoints[index] = _viewpoints[last];
            _viewpoints[last] = default;
            _count = last;
            Removed?.Invoke(in removed);
            return true;
        }

        public void Read(List<Viewpoint> into) {
            if (into == null) {
                throw new ArgumentNullException(nameof(into));
            }

            into.Clear();

            for (var i = 0; i < _count; i++) {
                into.Add(_viewpoints[i]);
            }
        }

        private int IndexOf(ViewpointId id) {
            if (id.IsNone) {
                return -1;
            }

            for (var i = 0; i < _count; i++) {
                if (_viewpoints[i].Id == id) {
                    return i;
                }
            }

            return -1;
        }

        private static void RequirePosition(Vector3 position) {
            if (!IsFinite(position.x) || !IsFinite(position.y) || !IsFinite(position.z)) {
                throw new ArgumentOutOfRangeException(nameof(position), position,
                    "A position has finite components.");
            }
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private static void RequireRadius(float radius, string name) {
            if (!(radius >= 0f) || float.IsInfinity(radius)) {
                throw new ArgumentOutOfRangeException(name, radius, "A radius is a finite distance of zero or more.");
            }
        }
    }
}
