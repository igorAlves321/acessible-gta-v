using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace GTA
{
    /// <summary>A classe base dos scripts. O simulador chama os Disparar* no lugar do Script Hook V .NET.</summary>
    public abstract class Script
    {
        private readonly List<EventHandler> _tick = new List<EventHandler>();
        private readonly List<EventHandler> _abortado = new List<EventHandler>();
        private readonly List<KeyEventHandler> _desceu = new List<KeyEventHandler>();
        private readonly List<KeyEventHandler> _subiu = new List<KeyEventHandler>();

        public event EventHandler Tick { add => _tick.Add(value); remove => _tick.Remove(value); }
        public event EventHandler Aborted { add => _abortado.Add(value); remove => _abortado.Remove(value); }
        public event KeyEventHandler KeyDown { add => _desceu.Add(value); remove => _desceu.Remove(value); }
        public event KeyEventHandler KeyUp { add => _subiu.Add(value); remove => _subiu.Remove(value); }

        public string Name => GetType().Name;
        public string Filename => "";
        public string BaseDirectory => AppContext.BaseDirectory;
        public bool IsPaused => false;
        public bool IsRunning => true;
        public bool IsExecuting => true;
        protected int Interval { get; set; }

        public void Abort() => DispararAbortado();
        public void Pause() { }
        public void Resume() { }
        public static void Wait(int ms) => __Stub.Call<object>(null, "Script.Wait", ms);
        public static void Yield() => Wait(0);
        public string GetRelativeFilePath(string filePath) => filePath;

        public void DispararTick() { foreach (EventHandler h in _tick.ToArray()) h(this, EventArgs.Empty); }
        public void DispararAbortado() { foreach (EventHandler h in _abortado.ToArray()) h(this, EventArgs.Empty); }
        public void DispararTeclaDesceu(KeyEventArgs e) { foreach (KeyEventHandler h in _desceu.ToArray()) h(this, e); }
        public void DispararTeclaSubiu(KeyEventArgs e) { foreach (KeyEventHandler h in _subiu.ToArray()) h(this, e); }
    }
}

namespace System.Windows.Forms
{
    public delegate void KeyEventHandler(object sender, KeyEventArgs e);

    public class KeyEventArgs : EventArgs
    {
        public KeyEventArgs(Keys keyData) { KeyData = keyData; }

        public Keys KeyData { get; }
        public Keys KeyCode => KeyData & Keys.KeyCode;
        public Keys Modifiers => KeyData & Keys.Modifiers;
        public bool Control => (KeyData & Keys.Control) == Keys.Control;
        public bool Shift => (KeyData & Keys.Shift) == Keys.Shift;
        public bool Alt => (KeyData & Keys.Alt) == Keys.Alt;
        public int KeyValue => (int)KeyCode;
        public bool Handled { get; set; }
        public bool SuppressKeyPress { get; set; }
    }
}
