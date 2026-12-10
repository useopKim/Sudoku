using System.Collections.Generic;

namespace Sudoku.Core
{
    public interface ICommand
    {
        void Do(PlayBoard b);
        void Undo(PlayBoard b);
    }

    /// <summary>숫자 입력(또는 힌트). 정답이면 이웃 메모를 자동 제거하고 Undo 시 복원한다.</summary>
    public sealed class PlaceNumberCommand : ICommand
    {
        readonly int _i, _n; readonly bool _asHint; readonly bool _autoRemoveNotes;
        int _prevValue; ushort _prevNotes; bool _prevHint;
        readonly List<KeyValuePair<int, ushort>> _peerNotes = new List<KeyValuePair<int, ushort>>();
        public bool IsCorrect { get; private set; }

        public PlaceNumberCommand(int index, int number, bool asHint = false, bool autoRemoveNotes = true)
        { _i = index; _n = number; _asHint = asHint; _autoRemoveNotes = autoRemoveNotes; }

        public void Do(PlayBoard b)
        {
            _prevValue = b.Values[_i]; _prevNotes = b.Notes[_i]; _prevHint = b.IsHint[_i];
            b.SetValue(_i, _n, _asHint);
            b.SetNotes(_i, 0);
            IsCorrect = _n == b.Solution[_i];
            _peerNotes.Clear();
            if (!IsCorrect || !_autoRemoveNotes) return;
            int bit = Bits.Bit(_n);
            foreach (int p in Geo.Peers[_i])
                if ((b.Notes[p] & bit) != 0)
                {
                    _peerNotes.Add(new KeyValuePair<int, ushort>(p, b.Notes[p]));
                    b.SetNotes(p, (ushort)(b.Notes[p] & ~bit));
                }
        }

        public void Undo(PlayBoard b)
        {
            foreach (var kv in _peerNotes) b.SetNotes(kv.Key, kv.Value);
            b.SetNotes(_i, _prevNotes);
            b.SetValue(_i, _prevValue, _prevHint);
        }
    }

    public sealed class ToggleNoteCommand : ICommand
    {
        readonly int _i, _n; ushort _prev;
        public ToggleNoteCommand(int index, int number) { _i = index; _n = number; }
        public void Do(PlayBoard b) { _prev = b.Notes[_i]; b.SetNotes(_i, (ushort)(_prev ^ Bits.Bit(_n))); }
        public void Undo(PlayBoard b) => b.SetNotes(_i, _prev);
    }

    public sealed class EraseCommand : ICommand
    {
        readonly int _i; int _prevValue; ushort _prevNotes;
        public EraseCommand(int index) { _i = index; }
        public void Do(PlayBoard b) { _prevValue = b.Values[_i]; _prevNotes = b.Notes[_i]; b.SetValue(_i, 0); b.SetNotes(_i, 0); }
        public void Undo(PlayBoard b) { b.SetNotes(_i, _prevNotes); b.SetValue(_i, _prevValue); }
    }

    /// <summary>모든 빈 칸의 메모를 현재 (정답으로 확정된 칸 기준) 후보로 채운다. Undo 시 이전 메모로 복원.</summary>
    public sealed class AutoNotesCommand : ICommand
    {
        ushort[] _prev;

        public void Do(PlayBoard b)
        {
            _prev = (ushort[])b.Notes.Clone();
            var g = b.ToGrid(correctOnly: true);
            for (int i = 0; i < Geo.Cells; i++)
                if (b.IsEmpty(i)) { ushort c = g.Candidates(i); if (b.Notes[i] != c) b.SetNotes(i, c); }
        }

        public void Undo(PlayBoard b)
        {
            for (int i = 0; i < Geo.Cells; i++) if (b.Notes[i] != _prev[i]) b.SetNotes(i, _prev[i]);
        }
    }
}
