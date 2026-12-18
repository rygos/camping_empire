using System;
using System.IO;
using CampingEmpire.Core;
using NUnit.Framework;

namespace CampingEmpire.Tests
{
    public sealed class MachineYardIntegrityTests
    {
        [Test]
        public void OverflowRejectsTheWholeTickForBothOperators()
        {
            var yard = MachineYard.Open();
            yard.Tick(int.MaxValue - 1);
            yard.Board(MachineYard.RiderId, MachineYard.PlayerId);
            yard.Reserve(MachineYard.TrimmerId, MachineYard.KeeperId);
            yard.Tick(1);
            string before = yard.Save();

            Assert.Throws<OverflowException>(() => yard.Tick(1));
            Assert.That(yard.Save(), Is.EqualTo(before));
        }

        [TestCase("rig.trailer 7 2500 40 0 - -", "rig.trailer 7 2500 40 0 actor.player actor.player")]
        [TestCase("rig.trimmer 2 300 40 0 - -", "rig.trimmer 2 300 40 0 actor.keeper actor.keeper")]
        [TestCase("rig.plow 8 3000 40 0 - -", "rig.plow 8 3000 39 1 - -")]
        [TestCase("rig.cart 4 800 40 0 - -", "rig.cart 4 800 41 0 - -")]
        [TestCase("rig.cart 4 800 40 0 - -", "rig.cart 4 800 40 1 - -")]
        [TestCase("rig.cart 4 800 40 0 - -", "rig.cart 4 800 38 2 - -")]
        [TestCase("rig.cart 4 800 40 0 - -", "rig.cart 4 4000 40 0 - -")]
        [TestCase("rig.cart 4 800 40 0 - -", "rig.cart 4 800 40 0 - actor.player")]
        [TestCase("rig.cart 4 800 40 0 - -", "rig.cart 4 800 40 0 actor.player actor.keeper")]
        [TestCase("rig.cart 4 800 40 0 - -", "rig.cart 4 800 40 0 actor.unknown -")]
        [TestCase("rig.cart 4 800 40 0 - -", "rig.cart 5 800 40 0 - -")]
        [TestCase("rig.cart 4 800 40 0 - -", "rig.van 6 1800 40 0 - -")]
        [TestCase("rig.cart 4 800 40 0 - -", "rig.cart 4 100 40 0 actor.player -")]
        public void LoadRejectsImpossibleMachineState(string original, string damaged)
        {
            var yard = MachineYard.Open();
            yard.Tick(1);
            string save = yard.Save().Replace(original, damaged);

            Assert.Throws<InvalidDataException>(() => MachineYard.Load(save));
        }

        [Test]
        public void VersionOneRestoresTheOriginalParkingBayAfterAReservedMove()
        {
            const string original = "1\nclock 7\npaused 0\nviewer 1300\nmachines 8\n"
                + "rig.cart 4 4000 33 7 actor.player -\nrig.plow 8 3000 40 0 - -\n"
                + "rig.rider 1 0 40 0 - -\nrig.tractor 5 1200 40 0 - -\n"
                + "rig.trailer 7 2500 40 0 - -\nrig.trimmer 2 300 40 0 - -\n"
                + "rig.van 6 1800 40 0 - -\nrig.washer 3 500 36 4 actor.keeper -\n";

            var restored = MachineYard.Load(original);

            Assert.That(restored.Save(), Is.EqualTo(original));
            Assert.That(restored.ReturnMachine(MachineYard.CartId, MachineYard.PlayerId).Place, Is.EqualTo(800));
            restored.Tick(1);
            Assert.That(restored.Find(MachineYard.WasherId).Fuel, Is.EqualTo(35));
        }

        [Test]
        public void LoadRejectsMoreConcurrentRuntimeThanThereAreOperators()
        {
            var yard = MachineYard.Open();
            yard.Board(MachineYard.RiderId, MachineYard.PlayerId);
            yard.Reserve(MachineYard.WasherId, MachineYard.KeeperId);
            yard.Tick(1);
            string save = yard.Save().Replace("rig.cart 4 800 40 0", "rig.cart 4 800 39 1");

            Assert.Throws<InvalidDataException>(() => MachineYard.Load(save));
        }

        [Test]
        public void EmptyTankStopsOnlyItsMachineWhenTheWorldAdvances()
        {
            var yard = MachineYard.Open();
            yard.Board(MachineYard.RiderId, MachineYard.PlayerId);
            yard.Tick(MachineYard.OpeningFuel - 1);
            yard.Reserve(MachineYard.TrimmerId, MachineYard.KeeperId);
            yard.AdvanceMinute();
            var restored = MachineYard.Load(yard.Save());
            Assert.Throws<InvalidDataException>(() => restored.Tick(1));

            restored.AdvanceMinute();

            Assert.That(restored.Clock, Is.EqualTo(MachineYard.OpeningFuel + 1));
            Assert.That(restored.Find(MachineYard.RiderId).Runtime, Is.EqualTo(MachineYard.OpeningFuel));
            Assert.That(restored.Find(MachineYard.RiderId).Fuel, Is.Zero);
            Assert.That(restored.Find(MachineYard.TrimmerId).Runtime, Is.EqualTo(2));
            Assert.That(restored.Find(MachineYard.TrimmerId).Fuel, Is.EqualTo(MachineYard.OpeningFuel - 2));
        }

        [Test]
        public void ReservedVehicleCannotRunUntilItsHolderBoards()
        {
            var yard = MachineYard.Open();
            yard.Reserve(MachineYard.VanId, MachineYard.PlayerId);
            string before = yard.Save();

            Assert.Throws<InvalidDataException>(() => yard.Run(MachineYard.VanId, MachineYard.PlayerId, 5));
            Assert.That(yard.Save(), Is.EqualTo(before));
        }

        [Test]
        public void EmptyVehicleCanBeReturnedButCannotDriveToANewBay()
        {
            var yard = MachineYard.Open();
            yard.Board(MachineYard.RiderId, MachineYard.PlayerId);
            yard.Move(MachineYard.RiderId, MachineYard.PlayerId, 4_000);
            yard.Tick(MachineYard.OpeningFuel);

            Assert.Throws<InvalidDataException>(() => yard.Move(MachineYard.RiderId, MachineYard.PlayerId, 6_000));
            Assert.That(yard.Find(MachineYard.RiderId).Place, Is.EqualTo(4_000));
            Assert.That(yard.ReturnMachine(MachineYard.RiderId, MachineYard.PlayerId).Place, Is.Zero);
        }

        [Test]
        public void EmptyTanksAndParkedAttachmentsSurviveAResume()
        {
            var yard = MachineYard.Open();
            yard.Board(MachineYard.CartId, MachineYard.PlayerId);
            yard.Reserve(MachineYard.WasherId, MachineYard.KeeperId);
            yard.Tick(MachineYard.OpeningFuel);
            yard.Disembark(MachineYard.CartId, MachineYard.PlayerId);
            yard.ReturnMachine(MachineYard.WasherId, MachineYard.KeeperId);
            yard.Reserve(MachineYard.TrailerId, MachineYard.KeeperId);
            yard.Move(MachineYard.TrailerId, MachineYard.KeeperId, 4_000);
            yard.Pause();

            var restored = MachineYard.Load(yard.Save());
            restored.Resume();
            restored.Tick(1);
            Assert.That(restored.Find(MachineYard.CartId).Holder, Is.EqualTo(MachineYard.PlayerId));
            Assert.That(restored.Find(MachineYard.WasherId).Fuel, Is.Zero);
            Assert.That(restored.Find(MachineYard.TrailerId).Runtime, Is.Zero);
            Assert.That(restored.ReturnMachine(MachineYard.TrailerId, MachineYard.KeeperId).Place, Is.EqualTo(2_500));
        }
    }
}
