// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.Logging;
using Spellbound.Core.ReferenceFrames;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests.DocumentationExamples {
    public sealed class MovingDeck : IReferenceFrame {
        private readonly Transform _deck;
        private readonly Vector3 _velocity;

        public MovingDeck(ReferenceFrameId id, Transform deck, Vector3 velocity) {
            Id = id;
            _deck = deck;
            _velocity = velocity;
        }

        public ReferenceFrameId Id { get; }

        public Pose WorldPose => new Pose(_deck.position, _deck.rotation);

        public Vector3 AngularVelocity => Vector3.zero;

        public Vector3 VelocityAt(Vector3 worldPoint) => _velocity;
    }

    public static class ReferenceFramePageExamples {
        public static void StoreAPoseInAFrame(Transform deckTransform, Vector3 position, Quaternion rotation) {
            var frames = new ReferenceFrameDirectory();
            var deck = new MovingDeck(new ReferenceFrameId(12), deckTransform, new Vector3(0f, 0f, 4f));

            if (!frames.TryRegister(deck)) {
                Log.Warn("A frame with the id " + deck.Id + " is already registered.");
            }

            var onDeck = ReferenceFramePose.FromWorld(new Pose(position, rotation), deck);

            if (frames.TryGet(onDeck.Frame, out var frame)) {
                var inWorld = onDeck.ToWorld(frame);
            }
        }

        public static void AskWhichWayIsUp(Vector3 position) {
            IUpProvider gravity = new ConstantUpProvider(Vector3.up);
            var up = gravity.UpAt(position);
            var planet = UpField.RadialFrom(0f, -500f, 0f);
        }
    }
}
