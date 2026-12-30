using System;
using System.Collections.Generic;
using IronCaravan.Collections;
using NUnit.Framework;

namespace IronCaravan.Tests
{
    public sealed class SortingTests
    {
        struct IntAsc : IComparer<int> { public int Compare(int a, int b) => a.CompareTo(b); }

        struct Item { public int Price; public int Order; }
        struct ByPrice : IComparer<Item> { public int Compare(Item a, Item b) => a.Price.CompareTo(b.Price); }

        static int[] RandomArray(int n, int seed, int max = 1000)
        {
            var rng = new Random(seed);
            var a = new int[n];
            for (int i = 0; i < n; i++) a[i] = rng.Next(max);
            return a;
        }

        static void AssertSorted(int[] a, int count)
        {
            for (int i = 1; i < count; i++) Assert.That(a[i - 1] <= a[i], $"index {i}");
        }

        static readonly int[] Sizes = { 0, 1, 2, 3, 15, 16, 17, 100, 1000, 10000 };

        [Test]
        public void InsertionSort_Sorts([ValueSource(nameof(Sizes))] int n)
        {
            if (n > 1000) return; // O(n^2): büyük girdi bu algoritmanın işi değil
            var a = RandomArray(n, n);
            Siralama.InsertionSort(a, n, new IntAsc());
            AssertSorted(a, n);
        }

        [Test]
        public void MergeSort_Sorts([ValueSource(nameof(Sizes))] int n)
        {
            var a = RandomArray(n, n + 1);
            Siralama.MergeSort(a, n, new int[n], new IntAsc());
            AssertSorted(a, n);
        }

        [Test]
        public void QuickSort_Sorts([ValueSource(nameof(Sizes))] int n)
        {
            var a = RandomArray(n, n + 2);
            Siralama.QuickSort(a, n, new IntAsc());
            AssertSorted(a, n);
        }

        [Test]
        public void HeapSort_Sorts([ValueSource(nameof(Sizes))] int n)
        {
            var a = RandomArray(n, n + 3);
            Siralama.HeapSort(a, n, new IntAsc());
            AssertSorted(a, n);
        }

        [Test]
        public void QuickSort_WorstCaseInputs_StillSorts()
        {
            int n = 5000;
            var sorted = new int[n]; var reversed = new int[n]; var equal = new int[n];
            for (int i = 0; i < n; i++) { sorted[i] = i; reversed[i] = n - i; equal[i] = 7; }
            Siralama.QuickSort(sorted, n, new IntAsc()); AssertSorted(sorted, n);
            Siralama.QuickSort(reversed, n, new IntAsc()); AssertSorted(reversed, n);
            Siralama.QuickSort(equal, n, new IntAsc()); AssertSorted(equal, n);
        }

        [Test]
        public void Sorts_KeepSameElements()
        {
            var a = RandomArray(500, 99, 50);
            var counts = new int[50];
            foreach (var x in a) counts[x]++;
            Siralama.QuickSort(a, a.Length, new IntAsc());
            foreach (var x in a) counts[x]--;
            foreach (var c in counts) Assert.That(c, Is.Zero);
        }

        [Test]
        public void MergeSort_IsStable()
        {
            var rng = new Random(5);
            var items = new Item[300];
            for (int i = 0; i < items.Length; i++) items[i] = new Item { Price = rng.Next(10), Order = i };
            Siralama.MergeSort(items, items.Length, new Item[items.Length], new ByPrice());
            for (int i = 1; i < items.Length; i++)
                if (items[i - 1].Price == items[i].Price) Assert.That(items[i - 1].Order < items[i].Order);
        }

        [Test]
        public void InsertionSort_IsStable()
        {
            var items = new[] { new Item { Price = 2, Order = 0 }, new Item { Price = 1, Order = 1 }, new Item { Price = 2, Order = 2 }, new Item { Price = 1, Order = 3 } };
            Siralama.InsertionSort(items, items.Length, new ByPrice());
            Assert.That(items[0].Order, Is.EqualTo(1));
            Assert.That(items[1].Order, Is.EqualTo(3));
            Assert.That(items[2].Order, Is.EqualTo(0));
            Assert.That(items[3].Order, Is.EqualTo(2));
        }

        [Test]
        public void MergeSort_BufferTooSmall_Throws()
        {
            Assert.Throws<ArgumentException>(() => Siralama.MergeSort(new int[10], 10, new int[5], new IntAsc()));
        }

        [Test]
        public void TopK_ReturnsLargestDescending()
        {
            var a = RandomArray(1000, 42);
            var top = new int[5];
            int written = Siralama.TopK(a, a.Length, 5, top, new IntAsc());

            var copy = (int[])a.Clone();
            Siralama.QuickSort(copy, copy.Length, new IntAsc());
            Assert.That(written, Is.EqualTo(5));
            for (int i = 0; i < 5; i++) Assert.That(top[i], Is.EqualTo(copy[copy.Length - 1 - i]));
        }

        [Test]
        public void TopK_FewerThanK()
        {
            var top = new int[5];
            int written = Siralama.TopK(new[] { 3, 9, 1 }, 3, 5, top, new IntAsc());
            Assert.That(written, Is.EqualTo(3));
            Assert.That(top[0], Is.EqualTo(9));
            Assert.That(top[1], Is.EqualTo(3));
            Assert.That(top[2], Is.EqualTo(1));
        }
    }
}
