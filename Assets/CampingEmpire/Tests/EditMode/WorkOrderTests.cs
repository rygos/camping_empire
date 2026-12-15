using System.IO;
using CampingEmpire.Core;
using CampingEmpire.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace CampingEmpire.Tests
{
    public sealed class WorkOrderTests
    {
        [TearDown]
        public void DestroyScreen()
        {
            var screens = UnityEngine.Object.FindObjectsByType<WorkScreen>(FindObjectsInactive.Include);
            foreach (var screen in screens)
            {
                if (screen != null)
                    UnityEngine.Object.DestroyImmediate(screen.gameObject);
            }
        }

        [Test]
        public void OneClaimSurvivesPauseSaveAndReassign()
        {
            WorkOrderBoard board = OpenBoard();
            InvalidDataException duplicate = Assert.Throws<InvalidDataException>(() =>
                board.Generate("order.mow2", "target.lawn", "skill.grounds", 100, "tool.mower", "mat.bag", 1, 5));
            Assert.That(duplicate.Message, Is.EqualTo("Work target already has an order."));
            Assert.That(board.ByPriority()[0].Id, Is.EqualTo("order.mow"));
            Assert.That(board.ByPriority()[1].Id, Is.EqualTo("order.leaf"));

            board.Claim("order.block1", "actor.player");
            InvalidDataException tool = Assert.Throws<InvalidDataException>(() => board.Claim("order.block2", "actor.keeper"));
            Assert.That(tool.Message, Is.EqualTo("Tool is reserved."));
            Assert.That(board.Find("order.block2").Status, Is.EqualTo(WorkStatus.Pending));
            WorkOrder cancelled = board.Cancel("order.block1", "weather");
            Assert.That(cancelled.Status, Is.EqualTo(WorkStatus.Cancelled));
            Assert.That(cancelled.Reason, Is.EqualTo("weather"));
            Assert.That(board.Find("order.block1").ActorId, Is.Null);

            board.Claim("order.rare1", "actor.player");
            InvalidDataException material = Assert.Throws<InvalidDataException>(() => board.Claim("order.rare2", "actor.keeper"));
            Assert.That(material.Message, Is.EqualTo("Material is short."));
            board.Cancel("order.rare1", "weather");
            Assert.That(board.Stock("mat.rare"), Is.EqualTo(1));

            board.Claim("order.leaf", "actor.keeper");
            board.Tick(WorkOrderBoard.LeaseMinutes);
            Assert.That(board.Find("order.leaf").Status, Is.EqualTo(WorkStatus.Pending));
            Assert.That(board.Find("order.leaf").RemainingMinutes, Is.EqualTo(40));
            Assert.That(board.Find("order.leaf").ActorId, Is.Null);
            Assert.That(board.Clock, Is.EqualTo(WorkOrderBoard.LeaseMinutes));

            WorkOrder claimed = board.Claim("order.mow", "actor.player");
            Assert.That(claimed.ActorId, Is.EqualTo("actor.player"));
            Assert.That(claimed.Status, Is.EqualTo(WorkStatus.Claimed));
            Assert.That(claimed.RemainingMinutes, Is.EqualTo(100));
            InvalidDataException race = Assert.Throws<InvalidDataException>(() => board.Claim("order.mow", "actor.keeper"));
            Assert.That(race.Message, Is.EqualTo("Order is already claimed."));
            Assert.That(board.Find("order.mow").ActorId, Is.EqualTo("actor.player"));

            board.Claim("order.leaf", "actor.keeper");
            InvalidDataException other = Assert.Throws<InvalidDataException>(() => board.Claim("order.leaf", "actor.other"));
            Assert.That(other.Message, Is.EqualTo("Order is already claimed."));
            InvalidDataException busy = Assert.Throws<InvalidDataException>(() => board.Claim("order.skill", "actor.player"));
            Assert.That(busy.Message, Is.EqualTo("Actor already has a claim."));
            board.Release("order.leaf");
            Assert.That(board.Find("order.leaf").RemainingMinutes, Is.EqualTo(40));
            Assert.That(board.Find("order.leaf").Status, Is.EqualTo(WorkStatus.Pending));

            InvalidDataException skill = Assert.Throws<InvalidDataException>(() => board.Claim("order.skill", "actor.novice"));
            Assert.That(skill.Message, Is.EqualTo("Actor lacks the skill."));
            Assert.That(board.Find("order.skill").Status, Is.EqualTo(WorkStatus.Pending));

            WorkOrder started = board.Start("order.mow");
            Assert.That(started.RemainingMinutes, Is.EqualTo(100));
            Assert.That(started.Status, Is.EqualTo(WorkStatus.InProgress));
            board.Tick(40);
            Assert.That(board.Find("order.mow").RemainingMinutes, Is.EqualTo(60));
            Assert.That(board.Clock, Is.EqualTo(WorkOrderBoard.LeaseMinutes + 40));
            board.Pause();
            InvalidDataException paused = Assert.Throws<InvalidDataException>(() => board.Tick(10));
            Assert.That(paused.Message, Is.EqualTo("Work is paused."));
            Assert.That(board.Find("order.mow").RemainingMinutes, Is.EqualTo(60));

            WorkOrderBoard loaded = WorkOrderBoard.Load(board.Save());
            Assert.That(loaded.Paused, Is.True);
            Assert.That(loaded.Clock, Is.EqualTo(board.Clock));
            Assert.That(loaded.Find("order.mow").RemainingMinutes, Is.EqualTo(60));
            Assert.That(loaded.Find("order.mow").ActorId, Is.EqualTo("actor.player"));
            Assert.That(loaded.Find("order.mow").Status, Is.EqualTo(WorkStatus.InProgress));
            Assert.That(loaded.Find("order.block1").Status, Is.EqualTo(WorkStatus.Cancelled));
            Assert.That(loaded.Find("order.block1").Reason, Is.EqualTo("weather"));
            Assert.That(board.Find("order.mow").RemainingMinutes, Is.EqualTo(60));

            WorkOrder released = loaded.Release("order.mow");
            Assert.That(released.Status, Is.EqualTo(WorkStatus.Pending));
            Assert.That(released.RemainingMinutes, Is.EqualTo(60));
            Assert.That(released.ActorId, Is.Null);
            WorkOrder again = loaded.Claim("order.mow", "actor.keeper");
            Assert.That(again.RemainingMinutes, Is.EqualTo(60));
            Assert.That(again.ActorId, Is.EqualTo("actor.keeper"));
            loaded.Resume();
            loaded.Start("order.mow");
            loaded.Tick(60);
            Assert.That(loaded.Find("order.mow").Status, Is.EqualTo(WorkStatus.Completed));
            Assert.That(loaded.Find("order.mow").RemainingMinutes, Is.EqualTo(0));
            Assert.That(loaded.Results.Count, Is.EqualTo(1));
            Assert.That(loaded.Results[0].OrderId, Is.EqualTo("order.mow"));
            Assert.That(loaded.Results[0].TargetId, Is.EqualTo("target.lawn"));
            Assert.That(loaded.Stock("mat.bag"), Is.EqualTo(1));
            loaded.Tick(30);
            Assert.That(loaded.Results.Count, Is.EqualTo(1));
            Assert.That(loaded.Stock("mat.bag"), Is.EqualTo(1));

            WorkOrderBoard restored = WorkOrderBoard.Load(loaded.Save());
            Assert.That(restored.Results.Count, Is.EqualTo(1));
            restored.Tick(15);
            Assert.That(restored.Results.Count, Is.EqualTo(1));
            Assert.That(restored.Stock("mat.bag"), Is.EqualTo(1));
            Assert.That(SaveDocument.CurrentSchemaVersion, Is.EqualTo(2));
        }

        [Test]
        public void TheBoardShowsWhoHoldsTheClaim()
        {
            WorkOrderBoard board = WorkOrderBoard.Open();
            board.AddActor("actor.player", WorkActorKind.Player, "skill.grounds");
            board.AddActor("actor.keeper", WorkActorKind.Npc, "skill.grounds");
            board.AddTool("tool.mower");
            board.AddMaterial("mat.bag", 2);
            board.Generate("order.mow", "target.lawn", "skill.grounds", 100, "tool.mower", "mat.bag", 1, 5);

            WorkScreen screen = NewScreen();
            screen.Show(board, "order.mow", GameLanguage.German);
            VisualElement root = screen.GetComponent<UIDocument>().rootVisualElement;
            Assert.That(root.Q<Label>("work-title").text, Is.EqualTo("Arbeit"));
            Assert.That(root.Q<Label>("status-caption").text, Is.EqualTo("Status"));
            Assert.That(root.Q<Label>("status-value").text, Is.EqualTo("offen"));
            Assert.That(root.Q<Label>("actor-caption").text, Is.EqualTo("Akteur"));
            Assert.That(root.Q<Label>("actor-id").text, Is.EqualTo("niemand"));
            Assert.That(root.Q<Label>("progress-caption").text, Is.EqualTo("Rest"));
            Assert.That(root.Q<Label>("progress-value").text, Is.EqualTo("100"));
            Assert.That(root.Q<Label>("priority-caption").text, Is.EqualTo("Priorität"));
            Assert.That(root.Q<Label>("priority-value").text, Is.EqualTo("5"));
            Assert.That(root.Q<Label>("result-caption").text, Is.EqualTo("Ausgabe"));
            Assert.That(root.Q<Label>("result-value").text, Is.EqualTo("0"));
            Assert.That(root.Q<Button>("claim").text, Is.EqualTo("Übernehmen"));
            Assert.That(root.Q<Button>("work").text, Is.EqualTo("Arbeiten"));
            Assert.That(root.Q<Button>("release").text, Is.EqualTo("Abgeben"));
            Assert.That(root.Q<Button>("toggle-pause").text, Is.EqualTo("Pause"));
            Assert.That(root.Q<Button>("toggle-language").text, Is.EqualTo("Sprache: Deutsch"));
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo(string.Empty));

            screen.Arm("actor.player");
            screen.Claim();
            Assert.That(root.Q<Label>("status-value").text, Is.EqualTo("übernommen"));
            Assert.That(root.Q<Label>("actor-id").text, Is.EqualTo("actor.player"));
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo(string.Empty));
            screen.Arm("actor.keeper");
            screen.Claim();
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo("Order is already claimed."));
            Assert.That(root.Q<Label>("actor-id").text, Is.EqualTo("actor.player"));
            Assert.That(root.Q<Label>("status-value").text, Is.EqualTo("übernommen"));

            screen.Work();
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo(string.Empty));
            Assert.That(root.Q<Label>("status-value").text, Is.EqualTo("in Arbeit"));
            Assert.That(root.Q<Label>("progress-value").text, Is.EqualTo("90"));
            Assert.That(root.Q<Label>("result-value").text, Is.EqualTo("0"));
            screen.TogglePause();
            Assert.That(root.Q<Button>("toggle-pause").text, Is.EqualTo("Weiter"));
            screen.Work();
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo("Work is paused."));
            Assert.That(root.Q<Label>("progress-value").text, Is.EqualTo("90"));
            Assert.That(root.Q<Label>("actor-id").text, Is.EqualTo("actor.player"));

            screen.UseLanguage(GameLanguage.English);
            Assert.That(root.Q<Label>("work-title").text, Is.EqualTo("Work"));
            Assert.That(root.Q<Label>("status-caption").text, Is.EqualTo("Status"));
            Assert.That(root.Q<Label>("status-value").text, Is.EqualTo("in progress"));
            Assert.That(root.Q<Label>("actor-caption").text, Is.EqualTo("Actor"));
            Assert.That(root.Q<Label>("actor-id").text, Is.EqualTo("actor.player"));
            Assert.That(root.Q<Label>("progress-caption").text, Is.EqualTo("Remaining"));
            Assert.That(root.Q<Label>("progress-value").text, Is.EqualTo("90"));
            Assert.That(root.Q<Label>("priority-caption").text, Is.EqualTo("Priority"));
            Assert.That(root.Q<Label>("result-caption").text, Is.EqualTo("Output"));
            Assert.That(root.Q<Label>("result-value").text, Is.EqualTo("0"));
            Assert.That(root.Q<Button>("claim").text, Is.EqualTo("Claim"));
            Assert.That(root.Q<Button>("work").text, Is.EqualTo("Work"));
            Assert.That(root.Q<Button>("release").text, Is.EqualTo("Release"));
            Assert.That(root.Q<Button>("toggle-pause").text, Is.EqualTo("Resume"));
            Assert.That(root.Q<Button>("toggle-language").text, Is.EqualTo("Language: English"));

            Assert.That(UnityEngine.Object.FindObjectsByType<UIDocument>(FindObjectsInactive.Include), Has.Length.EqualTo(1));
            Assert.That(screen.GetComponent<AudioListener>() == null, Is.True);
            Assert.That(SaveDocument.CurrentSchemaVersion, Is.EqualTo(2));
        }

        private static WorkOrderBoard OpenBoard()
        {
            var board = WorkOrderBoard.Open();
            board.AddActor("actor.player", WorkActorKind.Player, "skill.grounds");
            board.AddActor("actor.keeper", WorkActorKind.Npc, "skill.grounds");
            board.AddActor("actor.other", WorkActorKind.Npc, "skill.grounds");
            board.AddActor("actor.novice", WorkActorKind.Npc, "skill.desk");
            board.AddTool("tool.mower");
            board.AddTool("tool.rake");
            board.AddTool("tool.brush");
            board.AddTool("tool.spare");
            board.AddMaterial("mat.bag", 2);
            board.AddMaterial("mat.rare", 1);
            board.Generate("order.mow", "target.lawn", "skill.grounds", 100, "tool.mower", "mat.bag", 1, 5);
            board.Generate("order.leaf", "target.hedge", "skill.grounds", 40, "tool.rake", "mat.bag", 1, 1);
            board.Generate("order.block1", "target.block1", "skill.grounds", 20, "tool.mower", "mat.bag", 1, 0);
            board.Generate("order.block2", "target.block2", "skill.grounds", 20, "tool.mower", "mat.bag", 1, 0);
            board.Generate("order.rare1", "target.rare1", "skill.grounds", 20, "tool.brush", "mat.rare", 1, 0);
            board.Generate("order.rare2", "target.rare2", "skill.grounds", 20, "tool.spare", "mat.rare", 1, 0);
            board.Generate("order.skill", "target.gate", "skill.grounds", 20, "tool.rake", "mat.bag", 1, 0);
            return board;
        }

        private static WorkScreen NewScreen()
        {
            var host = new GameObject("Work Screen");
            var document = host.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(
                "Assets/CampingEmpire/UI/OfflinePanelSettings.asset");
            Assert.That(document.panelSettings, Is.Not.Null);
            return host.AddComponent<WorkScreen>();
        }
    }
}
