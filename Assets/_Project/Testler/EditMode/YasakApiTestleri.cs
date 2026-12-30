using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace IronCaravan.Tests
{
    // Takım sözleşmesi: oyun kodunda hazır koleksiyon ve sıralama yasak.
    public sealed class YasakApiTestleri
    {
        static readonly (string pattern, string why)[] Banned =
        {
            (@"\bStack<", "DiziYigin kullan"),
            (@"\bQueue<", "HalkaKuyruk kullan"),
            (@"\bLinkedList<", "CiftBagliListe kullan"),
            (@"\bPriorityQueue<", "OncelikKuyrugu kullan"),
            (@"\.Sort\(", "Siralama.* kullan"),
            (@"\bOrderBy(Descending)?\(", "Siralama.* kullan"),
            (@"using\s+System\.Linq", "LINQ yasak (GC)"),
            (@"\bSendMessage\(", "C# event kullan"),
        };

        [Test]
        public void GameplayCode_UsesNoBannedApis()
        {
            string scripts = Path.Combine(Application.dataPath, "_Project", "Scriptler");
            var errors = new System.Text.StringBuilder();
            foreach (var file in Directory.GetFiles(scripts, "*.cs", SearchOption.AllDirectories))
            {
                if (file.Replace('\\', '/').Contains("/4_EditorAraclari/")) continue; // editör araçları serbest
                string[] lines = File.ReadAllLines(file);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    int comment = line.IndexOf("//", System.StringComparison.Ordinal);
                    if (comment >= 0) line = line.Substring(0, comment);
                    foreach (var (pattern, why) in Banned)
                        if (Regex.IsMatch(line, pattern))
                            errors.AppendLine($"{Path.GetFileName(file)}:{i + 1}  {pattern}  -> {why}");
                }
            }
            Assert.That(errors.Length, Is.Zero, "Yasak API:\n" + errors);
        }
    }
}
