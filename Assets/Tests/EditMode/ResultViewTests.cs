using System.Reflection;
using CubeRhythm.Application;
using CubeRhythm.Contracts;
using CubeRhythm.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace CubeRhythm.Tests
{
    public class ResultViewTests
    {
        [Test]
        public void AT_A138_Result_MenuButtonReturnsToRoof()
        {
            var root = new GameObject("Controller");
            var menu = new GameObject("Menu").AddComponent<Button>();
            PlayerMotor motor = PlayerFactory.New(out PlayerFactory.Renderers views);
            try
            {
                PlayfieldLayout layout = SimFactory.Layout();
                var controller = root.AddComponent<GameSessionController>();
                controller.Configure(layout, null, motor, null, null, null);
                controller.StartNew();
                controller.Simulation.Life.LoseOne();
                controller.Simulation.Life.LoseOne();
                SimFactory.PlaceMob(controller.Simulation, Lane.Low, LightColor.Red, layout.playerX);
                controller.Tick(1f / 60f);
                Assert.AreEqual(GamePhase.Result, controller.Phase);

                var view = root.AddComponent<ResultView>();
                view.Configure(controller, null, null, null, null, menu);
                // Edit Mode 不會自動呼叫 OnEnable。
                typeof(ResultView).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(view, null);
                menu.onClick.Invoke();

                Assert.AreEqual(GamePhase.Menu, controller.Phase);
                Assert.IsFalse(controller.PlayerFalling);
                Assert.IsTrue(views.Body.enabled);
                Assert.AreEqual(layout.roofY, motor.transform.position.y);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(menu.gameObject);
                Object.DestroyImmediate(motor.gameObject);
            }
        }
    }
}
