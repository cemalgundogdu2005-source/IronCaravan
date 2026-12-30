using System;
using IronCaravan.Collections;
using NUnit.Framework;

namespace IronCaravan.Tests
{
    public sealed class DoublyLinkedListTests
    {
        static int[] Forward(CiftBagliListe<int> l)
        {
            var r = new int[l.Count]; int i = 0;
            for (var n = l.Head; n != null; n = n.Next) r[i++] = n.Value;
            return r;
        }

        static int[] Backward(CiftBagliListe<int> l)
        {
            var r = new int[l.Count]; int i = 0;
            for (var n = l.Tail; n != null; n = n.Prev) r[i++] = n.Value;
            return r;
        }

        static CiftBagliListe<int> Of(params int[] values)
        {
            var l = new CiftBagliListe<int>();
            foreach (var v in values) l.AddLast(v);
            return l;
        }

        [Test]
        public void AddFirst_AddLast_LinksBothWays()
        {
            var l = new CiftBagliListe<int>();
            l.AddLast(2); l.AddLast(3); l.AddFirst(1);
            Assert.That(Forward(l), Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.That(Backward(l), Is.EqualTo(new[] { 3, 2, 1 }));
        }

        [Test]
        public void InsertAfter_Middle_And_Tail()
        {
            var l = Of(1, 3);
            l.InsertAfter(l.Head, 2);
            l.InsertAfter(l.Tail, 4);
            Assert.That(Forward(l), Is.EqualTo(new[] { 1, 2, 3, 4 }));
            Assert.That(Backward(l), Is.EqualTo(new[] { 4, 3, 2, 1 }));
            Assert.That(l.Tail.Value, Is.EqualTo(4));
        }

        [Test]
        public void InsertBefore_Head()
        {
            var l = Of(2, 3);
            l.InsertBefore(l.Head, 1);
            Assert.That(Forward(l), Is.EqualTo(new[] { 1, 2, 3 }));
        }

        [Test]
        public void Remove_Head_Middle_Tail()
        {
            var l = Of(1, 2, 3, 4, 5);
            l.Remove(l.Head);
            l.Remove(l.NodeAt(1)); // 3
            l.Remove(l.Tail);
            Assert.That(Forward(l), Is.EqualTo(new[] { 2, 4 }));
            Assert.That(Backward(l), Is.EqualTo(new[] { 4, 2 }));
            Assert.That(l.Count, Is.EqualTo(2));
        }

        [Test]
        public void Remove_ForeignNode_Throws()
        {
            var a = Of(1); var b = Of(2);
            Assert.Throws<InvalidOperationException>(() => a.Remove(b.Head));
        }

        [Test]
        public void SplitAfter_Then_Concat_RestoresTrain()
        {
            var l = Of(0, 1, 2, 3, 4);
            var tail = l.SplitAfter(l.NodeAt(1)); // haydut 1 ile 2 arasını kesti
            Assert.That(Forward(l), Is.EqualTo(new[] { 0, 1 }));
            Assert.That(Forward(tail), Is.EqualTo(new[] { 2, 3, 4 }));
            Assert.That(tail.Head.Prev, Is.Null);
            Assert.That(l.Tail.Next, Is.Null);
            Assert.That(tail.Head.List, Is.SameAs(tail));

            l.Concat(tail); // geri bağlandı
            Assert.That(Forward(l), Is.EqualTo(new[] { 0, 1, 2, 3, 4 }));
            Assert.That(Backward(l), Is.EqualTo(new[] { 4, 3, 2, 1, 0 }));
            Assert.That(tail.Count, Is.Zero);
            Assert.That(l.NodeAt(3).List, Is.SameAs(l));
        }

        [Test]
        public void SplitAfter_Tail_ReturnsEmpty()
        {
            var l = Of(1, 2);
            var t = l.SplitAfter(l.Tail);
            Assert.That(t.Count, Is.Zero);
            Assert.That(l.Count, Is.EqualTo(2));
        }

        [Test]
        public void Reverse_Turntable()
        {
            var l = Of(1, 2, 3, 4);
            l.Reverse();
            Assert.That(Forward(l), Is.EqualTo(new[] { 4, 3, 2, 1 }));
            Assert.That(Backward(l), Is.EqualTo(new[] { 1, 2, 3, 4 }));
            var single = Of(7); single.Reverse();
            Assert.That(single.Head, Is.SameAs(single.Tail));
        }

        [Test]
        public void MergeSort_RelinksNodes_Stable()
        {
            var l = new CiftBagliListe<(int key, int order)>();
            int[] keys = { 5, 1, 4, 1, 3, 5, 2, 0, 4 };
            for (int i = 0; i < keys.Length; i++) l.AddLast((keys[i], i));
            var firstNode = l.Head;

            Siralama.MergeSort(l, new KeyComparer());

            Assert.That(l.Count, Is.EqualTo(keys.Length));
            var prev = l.Head; Assert.That(prev.Prev, Is.Null);
            for (var n = l.Head.Next; n != null; n = n.Next)
            {
                Assert.That(n.Prev, Is.SameAs(prev));
                Assert.That(prev.Value.key <= n.Value.key);
                if (prev.Value.key == n.Value.key) Assert.That(prev.Value.order < n.Value.order, "kararlılık");
                prev = n;
            }
            Assert.That(l.Tail, Is.SameAs(prev));
            Assert.That(firstNode.List, Is.SameAs(l)); // düğüm kopyalanmadı, yeniden bağlandı
        }

        struct KeyComparer : System.Collections.Generic.IComparer<(int key, int order)>
        {
            public int Compare((int key, int order) a, (int key, int order) b) => a.key.CompareTo(b.key);
        }
    }

    public sealed class RingBufferTests
    {
        [Test]
        public void PushBack_WhenFull_DropsOldest()
        {
            var b = new HalkaTampon<int>(3);
            for (int i = 1; i <= 5; i++) b.PushBack(i);
            Assert.That(b.Count, Is.EqualTo(3));
            Assert.That(b[0], Is.EqualTo(3));
            Assert.That(b[2], Is.EqualTo(5));
        }

        [Test]
        public void TryPopBack_ReturnsNewestFirst_LikeRewind()
        {
            var b = new HalkaTampon<int>(4);
            for (int i = 1; i <= 6; i++) b.PushBack(i); // kalan: 3,4,5,6
            Assert.That(b.TryPopBack(out var x) && x == 6);
            Assert.That(b.TryPopBack(out x) && x == 5);
            b.PushBack(9);
            Assert.That(b.TryPopFront(out x) && x == 3);
            Assert.That(b.TryPopBack(out x) && x == 9);
            Assert.That(b.TryPopBack(out x) && x == 4);
            Assert.That(b.TryPopBack(out _), Is.False);
        }

        [Test]
        public void TimeCompass_500Records_NeverGrows()
        {
            var b = new HalkaTampon<float>(500); // 50 Hz x 10 sn
            for (int i = 0; i < 2000; i++) b.PushBack(i);
            Assert.That(b.Count, Is.EqualTo(500));
            Assert.That(b.Capacity, Is.EqualTo(500));
            Assert.That(b[0], Is.EqualTo(1500f));
        }
    }

    public sealed class MinHeapTests
    {
        [Test]
        public void Pop_ReturnsInPriorityOrder()
        {
            var h = new OncelikKuyrugu<string, int>(2);
            h.Push("c", 3); h.Push("a", 1); h.Push("d", 4); h.Push("b", 2);
            Assert.That(h.Pop(), Is.EqualTo("a"));
            Assert.That(h.Pop(), Is.EqualTo("b"));
            Assert.That(h.Pop(), Is.EqualTo("c"));
            Assert.That(h.Pop(), Is.EqualTo("d"));
            Assert.Throws<InvalidOperationException>(() => h.Pop());
        }

        [Test]
        public void EqualPriority_KeepsArrivalOrder()
        {
            var h = new OncelikKuyrugu<string, int>();
            h.Push("yolcu1", 5); h.Push("vali", 0); h.Push("yolcu2", 5); h.Push("yolcu3", 5);
            Assert.That(h.Pop(), Is.EqualTo("vali")); // vali sırayı atlar
            Assert.That(h.Pop(), Is.EqualTo("yolcu1"));
            Assert.That(h.Pop(), Is.EqualTo("yolcu2"));
            Assert.That(h.Pop(), Is.EqualTo("yolcu3"));
        }

        [Test]
        public void Indexed_DecreaseKey_Reorders()
        {
            var h = new IndeksliOncelikKuyrugu(5);
            h.Push(0, 10f); h.Push(1, 20f); h.Push(2, 30f);
            Assert.That(h.TryUpdatePriority(2, 5f));
            Assert.That(h.TryUpdatePriority(4, 1f), Is.False); // yok
            Assert.That(h.Pop(), Is.EqualTo(2));
            Assert.That(h.Pop(), Is.EqualTo(0));
            Assert.That(h.Contains(0), Is.False);
            Assert.That(h.Contains(1));
        }

        [Test]
        public void Indexed_RandomPushes_PopSorted()
        {
            var rng = new Random(7);
            var h = new IndeksliOncelikKuyrugu(200);
            for (int i = 0; i < 200; i++) h.Push(i, (float)rng.NextDouble());
            for (int i = 0; i < 100; i++) h.TryUpdatePriority(rng.Next(200), (float)rng.NextDouble() * 0.5f);
            int count = 0;
            while (h.Count > 0) { h.Pop(); count++; }
            Assert.That(count, Is.EqualTo(200));
        }
    }
}
