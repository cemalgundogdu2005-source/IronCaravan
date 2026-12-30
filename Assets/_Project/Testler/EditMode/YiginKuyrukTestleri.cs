using System;
using IronCaravan.Collections;
using NUnit.Framework;

namespace IronCaravan.Tests
{
    public sealed class ArrayStackTests
    {
        [Test]
        public void Push_Pop_IsLifo()
        {
            var s = new DiziYigin<int>(2);
            s.Push(1); s.Push(2); s.Push(3); // 3. push büyütür
            Assert.That(s.Count, Is.EqualTo(3));
            Assert.That(s.Pop(), Is.EqualTo(3));
            Assert.That(s.Pop(), Is.EqualTo(2));
            Assert.That(s.Pop(), Is.EqualTo(1));
            Assert.That(s.IsEmpty);
        }

        [Test]
        public void Grow_DoublesCapacity_KeepsOrder()
        {
            var s = new DiziYigin<int>(4);
            for (int i = 0; i < 9; i++) s.Push(i);
            Assert.That(s.Capacity, Is.EqualTo(16));
            for (int i = 8; i >= 0; i--) Assert.That(s.Pop(), Is.EqualTo(i));
        }

        [Test]
        public void Pop_OnEmpty_Throws_TryPop_ReturnsFalse()
        {
            var s = new DiziYigin<string>();
            Assert.Throws<InvalidOperationException>(() => s.Pop());
            Assert.Throws<InvalidOperationException>(() => s.Peek());
            Assert.That(s.TryPop(out var v), Is.False);
            Assert.That(v, Is.Null);
        }

        [Test]
        public void Peek_And_PeekAt_DoNotRemove()
        {
            var s = new DiziYigin<int>();
            s.Push(10); s.Push(20); s.Push(30);
            Assert.That(s.Peek(), Is.EqualTo(30));
            Assert.That(s.PeekAt(2), Is.EqualTo(10));
            Assert.That(s.Count, Is.EqualTo(3));
            Assert.Throws<ArgumentOutOfRangeException>(() => s.PeekAt(3));
        }

        [Test]
        public void Clear_ResetsAndIsReusable()
        {
            var s = new DiziYigin<int>();
            s.Push(1); s.Push(2);
            s.Clear();
            Assert.That(s.Count, Is.Zero);
            s.Push(5);
            Assert.That(s.Pop(), Is.EqualTo(5));
        }
    }

    public sealed class RingQueueTests
    {
        static int[] Drain(HalkaKuyruk<int> q)
        {
            var result = new int[q.Count];
            for (int i = 0; i < result.Length; i++) result[i] = q.Dequeue();
            return result;
        }

        [Test]
        public void Enqueue_Dequeue_IsFifo()
        {
            var q = new HalkaKuyruk<int>(4);
            q.Enqueue(1); q.Enqueue(2); q.Enqueue(3);
            Assert.That(Drain(q), Is.EqualTo(new[] { 1, 2, 3 }));
        }

        [Test]
        public void Enqueue_AfterWrap_GrowKeepsOrder()
        {
            var q = new HalkaKuyruk<int>(capacity: 4);
            q.Enqueue(1); q.Enqueue(2); q.Enqueue(3);
            q.Dequeue(); q.Dequeue();                 // baş ilerledi
            for (int i = 4; i <= 7; i++) q.Enqueue(i); // sarma + büyüme
            Assert.That(q.Capacity, Is.EqualTo(8));
            Assert.That(Drain(q), Is.EqualTo(new[] { 3, 4, 5, 6, 7 }));
        }

        [Test]
        public void Wrap_WithoutGrow_KeepsOrder()
        {
            var q = new HalkaKuyruk<int>(3);
            for (int round = 0; round < 10; round++)
            {
                q.Enqueue(round);
                Assert.That(q.Dequeue(), Is.EqualTo(round));
            }
            Assert.That(q.Capacity, Is.EqualTo(3));
        }

        [Test]
        public void Indexer_ReadsFromHead()
        {
            var q = new HalkaKuyruk<int>(3);
            q.Enqueue(1); q.Enqueue(2); q.Dequeue(); q.Enqueue(3); q.Enqueue(4); // sarmış: [2,3,4]
            Assert.That(q[0], Is.EqualTo(2));
            Assert.That(q[2], Is.EqualTo(4));
            Assert.Throws<ArgumentOutOfRangeException>(() => { var _ = q[3]; });
        }

        [Test]
        public void Dequeue_OnEmpty_Throws_TryDequeue_ReturnsFalse()
        {
            var q = new HalkaKuyruk<int>();
            Assert.Throws<InvalidOperationException>(() => q.Dequeue());
            Assert.That(q.TryDequeue(out _), Is.False);
            Assert.That(q.TryPeek(out _), Is.False);
        }

        [Test]
        public void Clear_WhenWrapped_ResetsAndIsReusable()
        {
            var q = new HalkaKuyruk<int>(4);
            for (int i = 0; i < 4; i++) q.Enqueue(i);
            q.Dequeue(); q.Dequeue(); q.Enqueue(9); // sarmış durum
            q.Clear();
            Assert.That(q.Count, Is.Zero);
            q.Enqueue(42);
            Assert.That(q.Peek(), Is.EqualTo(42));
        }

        [Test]
        public void ManyOperations_MatchReferenceModel()
        {
            // Rastgele işlemler, basit dizi modeliyle karşılaştırılır
            var rng = new Random(1234);
            var q = new HalkaKuyruk<int>(2);
            var model = new int[10000];
            int mHead = 0, mTail = 0;
            for (int i = 0; i < 5000; i++)
            {
                if (rng.Next(3) > 0 || mHead == mTail) { q.Enqueue(i); model[mTail++] = i; }
                else Assert.That(q.Dequeue(), Is.EqualTo(model[mHead++]));
                Assert.That(q.Count, Is.EqualTo(mTail - mHead));
            }
        }
    }
}
