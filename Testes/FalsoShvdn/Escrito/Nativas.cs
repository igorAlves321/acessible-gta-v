using System;

namespace GTA.Native
{
    /// <summary>Um argumento de native: aqui só guarda o valor, pro mundo falso ler.</summary>
    public class InputArgument
    {
        public object Valor { get; }

        public InputArgument(object value) { Valor = value is InputArgument i ? i.Valor : value; }
        public InputArgument(ulong value) { Valor = value; }
        public InputArgument(IntPtr value) { Valor = value; }

        public override string ToString() => Valor?.ToString() ?? "null";

        public static implicit operator InputArgument(bool value) => new InputArgument(value);
        public static implicit operator InputArgument(byte value) => new InputArgument((object)value);
        public static implicit operator InputArgument(sbyte value) => new InputArgument((object)value);
        public static implicit operator InputArgument(short value) => new InputArgument((object)value);
        public static implicit operator InputArgument(ushort value) => new InputArgument((object)value);
        public static implicit operator InputArgument(int value) => new InputArgument((object)value);
        public static implicit operator InputArgument(uint value) => new InputArgument((object)value);
        public static implicit operator InputArgument(long value) => new InputArgument((object)value);
        public static implicit operator InputArgument(ulong value) => new InputArgument((object)value);
        public static implicit operator InputArgument(float value) => new InputArgument((object)value);
        public static implicit operator InputArgument(double value) => new InputArgument((object)value);
        public static implicit operator InputArgument(Enum value) => new InputArgument((object)value);
        public static implicit operator InputArgument(string value) => new InputArgument((object)value);
        public static implicit operator InputArgument(IntPtr value) => new InputArgument((object)value);
        public static implicit operator InputArgument(OutputArgument value) => new InputArgument((object)value);
    }

    /// <summary>Onde a native escreve a resposta: o mundo falso põe em Valor.</summary>
    public class OutputArgument : IDisposable
    {
        public object Valor { get; set; }

        public OutputArgument() { }
        public OutputArgument(object value) { Valor = value; }

        public void Dispose() { }
        protected virtual void Dispose(bool disposing) { }

        public T GetResult<T>() => __Stub.Converter<T>(Valor);
    }
}
