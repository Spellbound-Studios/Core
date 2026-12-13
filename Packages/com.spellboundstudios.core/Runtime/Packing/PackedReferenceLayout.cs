// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;

namespace Spellbound.Core.Packing {
    internal abstract class PackedReferenceLayoutBase {
        public uint Revision;
    }

    internal sealed unsafe class PackedReferenceLayout : PackedReferenceLayoutBase, IPacker {
        internal enum Grade : byte {
            None,
            First,
            Second
        }

        internal struct Position {
            public int Column;
            public float Height;
        }

        internal struct Pair<T> {
            public T First;
            public T Second;
        }

        internal struct Branch {
            public int Depth;
            public Branch[] Children;
            public List<Branch> Siblings;
        }

        internal struct Link {
            public int Mark;
            public Chain Back;
        }

        internal sealed class Chain {
            public int Count;
            public Chain Next;
            public Link Ahead;
        }

        internal sealed class Stamp {
            public readonly int Value;

            public Stamp(int value) => Value = value;
        }

        public string Label;
        public Grade Rank;
        public bool Enabled;
        public char Letter;
        public sbyte SignedSmall;
        public byte Small;
        public short Medium;
        public ushort UnsignedMedium;
        public int Whole;
        public uint UnsignedWhole;
        public long Large;
        public ulong UnsignedLarge;
        public float Ratio;
        public double Precise;
        public decimal Exact;
        public IntPtr Handle;
        public UIntPtr UnsignedHandle;
        public int* Cursor;
        public int[] Numbers;
        public List<int> Entries;
        public Dictionary<string, int> Totals;
        public HashSet<int> Tags;
        public Position Place;
        public Pair<int> Limits;
        public Branch Tree;
        public Link Joined;
        public IPacker Attachment;
        public PackedReferenceLayoutBase Parent;
        public object Payload;
        public Stamp Sealed;

        public void Pack(ref Span<byte> buffer) {
            Packer.WriteUInt(ref buffer, Revision);
            Packer.WriteString(ref buffer, Label);
            Packer.WriteByte(ref buffer, (byte)Rank);
            Packer.WriteBool(ref buffer, Enabled);
            Packer.WriteUShort(ref buffer, Letter);
            Packer.WriteSByte(ref buffer, SignedSmall);
            Packer.WriteByte(ref buffer, Small);
            Packer.WriteShort(ref buffer, Medium);
            Packer.WriteUShort(ref buffer, UnsignedMedium);
            Packer.WriteInt(ref buffer, Whole);
            Packer.WriteUInt(ref buffer, UnsignedWhole);
            Packer.WriteVarLong(ref buffer, Large);
            Packer.WriteULong(ref buffer, UnsignedLarge);
            Packer.WriteFloat(ref buffer, Ratio);
            Packer.WriteLong(ref buffer, BitConverter.DoubleToInt64Bits(Precise));

            foreach (var part in decimal.GetBits(Exact)) {
                Packer.WriteInt(ref buffer, part);
            }

            Packer.WriteLong(ref buffer, Handle.ToInt64());
            Packer.WriteULong(ref buffer, UnsignedHandle.ToUInt64());
            Packer.WriteBool(ref buffer, Cursor != null);
            Packer.WriteVarInt(ref buffer, Numbers.Length);

            foreach (var number in Numbers) {
                Packer.WriteInt(ref buffer, number);
            }

            Packer.PackIntList(ref buffer, Entries);
            Packer.WriteVarInt(ref buffer, Totals.Count);

            foreach (var total in Totals) {
                Packer.WriteString(ref buffer, total.Key);
                Packer.WriteInt(ref buffer, total.Value);
            }

            Packer.WriteVarInt(ref buffer, Tags.Count);

            foreach (var tag in Tags) {
                Packer.WriteInt(ref buffer, tag);
            }

            Packer.WriteInt(ref buffer, Place.Column);
            Packer.WriteFloat(ref buffer, Place.Height);
            Packer.WriteInt(ref buffer, Limits.First);
            Packer.WriteInt(ref buffer, Limits.Second);
            WriteBranch(ref buffer, Tree);
            WriteLink(ref buffer, Joined);
            Packer.WriteBool(ref buffer, Attachment != null);
            Packer.WriteBool(ref buffer, Parent != null);
            Packer.WriteBool(ref buffer, Payload != null);
            Packer.WriteBool(ref buffer, Sealed != null);

            if (Sealed != null) {
                Packer.WriteInt(ref buffer, Sealed.Value);
            }
        }

        public void Unpack(ref ReadOnlySpan<byte> buffer) {
            Revision = Packer.ReadUInt(ref buffer);
            Label = Packer.ReadString(ref buffer);
            Rank = (Grade)Packer.ReadByte(ref buffer);
            Enabled = Packer.ReadBool(ref buffer);
            Letter = (char)Packer.ReadUShort(ref buffer);
            SignedSmall = Packer.ReadSByte(ref buffer);
            Small = Packer.ReadByte(ref buffer);
            Medium = Packer.ReadShort(ref buffer);
            UnsignedMedium = Packer.ReadUShort(ref buffer);
            Whole = Packer.ReadInt(ref buffer);
            UnsignedWhole = Packer.ReadUInt(ref buffer);
            Large = Packer.ReadVarLong(ref buffer);
            UnsignedLarge = Packer.ReadULong(ref buffer);
            Ratio = Packer.ReadFloat(ref buffer);
            Precise = BitConverter.Int64BitsToDouble(Packer.ReadLong(ref buffer));
            var parts = new int[4];

            for (var index = 0; index < parts.Length; index++) {
                parts[index] = Packer.ReadInt(ref buffer);
            }

            Exact = new decimal(parts);
            Handle = new IntPtr(Packer.ReadLong(ref buffer));
            UnsignedHandle = new UIntPtr(Packer.ReadULong(ref buffer));
            Packer.ReadBool(ref buffer);
            Cursor = null;
            Numbers = new int[Packer.ReadVarInt(ref buffer)];

            for (var index = 0; index < Numbers.Length; index++) {
                Numbers[index] = Packer.ReadInt(ref buffer);
            }

            Entries = Packer.UnpackIntList(ref buffer);
            var totalCount = Packer.ReadVarInt(ref buffer);
            Totals = new Dictionary<string, int>(totalCount);

            for (var index = 0; index < totalCount; index++) {
                var name = Packer.ReadString(ref buffer);
                Totals.Add(name, Packer.ReadInt(ref buffer));
            }

            var tagCount = Packer.ReadVarInt(ref buffer);
            Tags = new HashSet<int>();

            for (var index = 0; index < tagCount; index++) {
                Tags.Add(Packer.ReadInt(ref buffer));
            }

            Place.Column = Packer.ReadInt(ref buffer);
            Place.Height = Packer.ReadFloat(ref buffer);
            Limits.First = Packer.ReadInt(ref buffer);
            Limits.Second = Packer.ReadInt(ref buffer);
            Tree = ReadBranch(ref buffer);
            Joined = ReadLink(ref buffer);
            Packer.ReadBool(ref buffer);
            Attachment = null;
            Packer.ReadBool(ref buffer);
            Parent = null;
            Payload = Packer.ReadBool(ref buffer) ? new object() : null;
            Sealed = Packer.ReadBool(ref buffer) ? new Stamp(Packer.ReadInt(ref buffer)) : null;
        }

        private static void WriteBranch(ref Span<byte> buffer, in Branch branch) {
            Packer.WriteInt(ref buffer, branch.Depth);
            Packer.WriteVarInt(ref buffer, branch.Children?.Length ?? 0);

            if (branch.Children != null) {
                foreach (var child in branch.Children) {
                    WriteBranch(ref buffer, child);
                }
            }

            Packer.WriteVarInt(ref buffer, branch.Siblings?.Count ?? 0);

            if (branch.Siblings != null) {
                foreach (var sibling in branch.Siblings) {
                    WriteBranch(ref buffer, sibling);
                }
            }
        }

        private static Branch ReadBranch(ref ReadOnlySpan<byte> buffer) {
            var branch = new Branch { Depth = Packer.ReadInt(ref buffer) };
            branch.Children = new Branch[Packer.ReadVarInt(ref buffer)];

            for (var index = 0; index < branch.Children.Length; index++) {
                branch.Children[index] = ReadBranch(ref buffer);
            }

            var siblingCount = Packer.ReadVarInt(ref buffer);
            branch.Siblings = new List<Branch>(siblingCount);

            for (var index = 0; index < siblingCount; index++) {
                branch.Siblings.Add(ReadBranch(ref buffer));
            }

            return branch;
        }

        private static void WriteLink(ref Span<byte> buffer, in Link link) {
            Packer.WriteInt(ref buffer, link.Mark);
            Packer.WriteBool(ref buffer, link.Back != null);

            if (link.Back != null) {
                WriteChain(ref buffer, link.Back);
            }
        }

        private static Link ReadLink(ref ReadOnlySpan<byte> buffer) {
            var link = new Link { Mark = Packer.ReadInt(ref buffer) };
            link.Back = Packer.ReadBool(ref buffer) ? ReadChain(ref buffer) : null;
            return link;
        }

        private static void WriteChain(ref Span<byte> buffer, Chain chain) {
            Packer.WriteInt(ref buffer, chain.Count);
            Packer.WriteBool(ref buffer, chain.Next != null);

            if (chain.Next != null) {
                WriteChain(ref buffer, chain.Next);
            }

            WriteLink(ref buffer, chain.Ahead);
        }

        private static Chain ReadChain(ref ReadOnlySpan<byte> buffer) {
            var chain = new Chain { Count = Packer.ReadInt(ref buffer) };
            chain.Next = Packer.ReadBool(ref buffer) ? ReadChain(ref buffer) : null;
            chain.Ahead = ReadLink(ref buffer);
            return chain;
        }
    }
}
