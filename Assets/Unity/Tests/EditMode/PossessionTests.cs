using System.Collections.Generic;
using Louna.Gameplay.Framework;
using NUnit.Framework;
using UnityEngine;

namespace Louna.Gameplay.Tests
{
    public class PossessionTests
    {
        // Minimal stand-ins: the rules live in the base classes, so the tests do
        // not need a NavMesh, a camera or input.
        private sealed class TestPawn : Pawn
        {
            public override bool TryMoveTo(Vector3 worldPosition, out Vector3 destination)
            {
                destination = worldPosition;
                return true;
            }

            public override bool TryGetDestination(Vector3 worldPosition, out Vector3 destination)
            {
                destination = worldPosition;
                return true;
            }
            public override void StopMoving() { }
        }

        private sealed class TestController : Controller { }

        private readonly List<GameObject> _created = new List<GameObject>();

        private T Create<T>(string name) where T : Component
        {
            var go = new GameObject(name);
            _created.Add(go);
            return go.AddComponent<T>();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _created)
            {
                Object.DestroyImmediate(go);
            }
            _created.Clear();
        }

        [Test]
        public void Possess_LinksBothSides()
        {
            var controller = Create<TestController>("Controller");
            var pawn = Create<TestPawn>("Pawn");

            controller.Possess(pawn);

            Assert.AreSame(pawn, controller.Pawn);
            Assert.AreSame(controller, pawn.Controller);
        }

        [Test]
        public void PossessingANewPawn_ReleasesThePreviousOne()
        {
            var controller = Create<TestController>("Controller");
            var first = Create<TestPawn>("First");
            var second = Create<TestPawn>("Second");

            controller.Possess(first);
            controller.Possess(second);

            Assert.IsFalse(first.IsPossessed);
            Assert.AreSame(second, controller.Pawn);
        }

        [Test]
        public void PossessingATakenPawn_TakesItFromTheOtherController()
        {
            var player = Create<TestController>("Player");
            var ai = Create<TestController>("AI");
            var pawn = Create<TestPawn>("Pawn");

            ai.Possess(pawn);
            player.Possess(pawn);

            Assert.IsNull(ai.Pawn);
            Assert.AreSame(player, pawn.Controller);
        }

        [Test]
        public void Unpossess_ClearsBothSides()
        {
            var controller = Create<TestController>("Controller");
            var pawn = Create<TestPawn>("Pawn");

            controller.Possess(pawn);
            controller.Unpossess();

            Assert.IsNull(controller.Pawn);
            Assert.IsFalse(pawn.IsPossessed);
        }
    }
}
