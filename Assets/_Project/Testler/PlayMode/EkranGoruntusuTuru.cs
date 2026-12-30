using System.Collections;
using System.IO;
using IronCaravan.Game;
using IronCaravan.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace IronCaravan.Tests
{
    // Oyunu dolaşıp ekran görüntüsü alır: Logs/shots/*.png. Arayüz kontrolü ve sunum görselleri için.
    public sealed class EkranGoruntusuTuru
    {
        [UnityTest]
        public IEnumerator CaptureTour()
        {
            SceneManager.LoadScene("World");
            yield return null;
            yield return null;
            var game = Object.FindObjectOfType<OyunYoneticisi>();
            var ui = Object.FindObjectOfType<ArayuzYoneticisi>();

            yield return Shot("01_menu");
            ui.Back();
            yield return new WaitForSeconds(0.6f);
            yield return Shot("02_station");
            ui.Show(ui.Market);
            game.AutoLoad();
            yield return Shot("03_market");
            ui.Back();
            ui.Show(ui.Workshop);
            yield return Shot("04_workshop");
            ui.Back();
            ui.Show(ui.Platform);
            yield return Shot("05_platform");
            ui.Back();
            ui.Show(ui.Map);
            yield return Shot("06_map");
            ui.Back();
            ui.Show(ui.Canyon);
            yield return Shot("07_canyon");
            ui.Back();

            ui.Depart();
            game.Train.Sim.SetState(game.Train.Sim.Distance + 40f, 12f);
            game.Director.TriggerBandits(3);
            yield return new WaitForSeconds(4f);
            yield return Shot("08_journey");
            ui.Show(ui.SiralamaTablosu);
            yield return Shot("09_leaderboard");
            Assert.Pass();
        }

        // Yakın çekim: modelleri, dokuları ve animasyonları gözle kontrol etmek için (arayüzsüz)
        [UnityTest]
        public IEnumerator CaptureCloseUps()
        {
            SceneManager.LoadScene("World");
            yield return null;
            yield return null;
            var game = Object.FindObjectOfType<OyunYoneticisi>();
            var ui = Object.FindObjectOfType<ArayuzYoneticisi>();
            ui.Back();
            yield return new WaitForSeconds(0.6f);
            Object.FindObjectOfType<View.KameraTakip>().enabled = false;
            var canvas = ui.GetComponentInChildren<Canvas>();
            canvas.enabled = false;

            // Biniş: sıranın başındakiler trene yürür
            var home = Object.FindObjectOfType<World.IstasyonGorunumu>().transform;
            game.BoardPassengers();
            yield return new WaitForSeconds(0.7f);
            yield return Look("c0_binis", home.position + home.forward * 16f + home.right * 2f + Vector3.up * 5f, home.position + home.forward * 6f);

            ui.Depart();
            game.Train.Sim.SetState(game.Train.Sim.Distance + 30f, 14f); // duman ve sallantı için hızlı giden tren
            yield return new WaitForSeconds(1.5f);

            foreach (var anim in Object.FindObjectsOfType<Animation>())
                Assert.That(anim.isPlaying, $"{anim.name} animasyonu oynamıyor");

            var loco = game.TrenGorunumu.Locomotive;
            yield return Look("c1_lokomotif", loco.position + loco.right * 7f + loco.forward * 4f + Vector3.up * 3f, loco.position + Vector3.up * 1.5f);
            yield return Look("c7_tekerlek", loco.position + loco.right * 5f + Vector3.up * 1.2f, loco.position + Vector3.up * 0.8f);
            yield return new WaitForSeconds(0.05f);
            yield return Look("c8_tekerlek_sonra", loco.position + loco.right * 5f + Vector3.up * 1.2f, loco.position + Vector3.up * 0.8f);
            yield return Look("c9_vagon_teker", loco.position + loco.right * 7f - loco.forward * 9f + Vector3.up * 1.2f, loco.position - loco.forward * 9f + Vector3.up * 0.8f);
            yield return Look("c2_tren_yan", loco.position + loco.right * 14f - loco.forward * 6f + Vector3.up * 5f, loco.position - loco.forward * 7f);
            var station = Object.FindObjectOfType<World.IstasyonGorunumu>().transform;
            yield return Look("c3_peron", station.position + station.right * -6f + station.forward * 12f + Vector3.up * 4f, station.position + Vector3.up);
            yield return Look("c4_istasyon", station.position + station.right * -4f - station.forward * 14f + Vector3.up * 6f, station.position + station.right * 7f + Vector3.up * 2f);
            foreach (var prefix in new[] { "Pole", "su_kulesi" })
            foreach (var t in Object.FindObjectsOfType<Transform>())
            {
                if (!t.name.StartsWith(prefix)) continue;
                yield return Look("c5_" + prefix, t.position + new Vector3(10f, 5f, -12f), t.position + Vector3.up * 3f);
                yield return Look("c6_" + prefix + "_ust", t.position + new Vector3(0.1f, 70f, 0f), t.position);
                break;
            }
            canvas.enabled = true;
            Assert.Pass();
        }

        static IEnumerator Look(string name, Vector3 from, Vector3 target)
        {
            var cam = Camera.main;
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(target - from));
            yield return Shot(name);
        }

        public static IEnumerator Shot(string name)
        {
            yield return null; // arayüz yerleşsin
            var cam = Camera.main;
            var canvas = Object.FindObjectOfType<ArayuzYoneticisi>().GetComponentInChildren<Canvas>();
            var rt = new RenderTexture(1920, 1080, 24);
            cam.targetTexture = rt;
            var mode = canvas.renderMode;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            Canvas.ForceUpdateCanvases();
            yield return null;
            Canvas.ForceUpdateCanvases();
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            canvas.renderMode = mode;
            rt.Release();

            string dir = Path.Combine(Application.dataPath, "..", "Logs", "shots");
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
        }
    }
}
