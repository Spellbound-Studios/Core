// Copyright (c) Spellbound Studios. All rights reserved.

using UnityEngine;

namespace Spellbound.Core.Viewpoints {
    public readonly struct Viewpoint {
        public readonly ViewpointId Id;
        public readonly Vector3 Position;
        public readonly float CollisionRadius;
        public readonly float DetailRadius;

        public Viewpoint(ViewpointId id, Vector3 position, float collisionRadius, float detailRadius) {
            Id = id;
            Position = position;
            CollisionRadius = collisionRadius;
            DetailRadius = detailRadius;
        }

        internal Viewpoint At(Vector3 position) => new Viewpoint(Id, position, CollisionRadius, DetailRadius);
    }
}
