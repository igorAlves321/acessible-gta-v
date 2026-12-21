using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

/// <summary>Marca o construtor escondido que todo tipo gerado tem, usado pelo mundo falso.</summary>
public sealed class __Marca
{
    public static readonly __Marca Valor = new __Marca();
}

/// <summary>Todo objeto da API falsa guarda o estado num dicionário: o que o mundo falso põe e o que o mod muda.</summary>
public interface __IStub
{
    Dictionary<string, object> __Bag { get; }
}

/// <summary>
/// Pra onde vai toda chamada da API falsa. O mundo falso registra um manipulador
/// por membro ("Entity.Position", "set:Entity.Position", "Function.Call").
/// Sem manipulador: o valor guardado no objeto, ou um padrão que não quebra.
/// </summary>
public static class __Stub
{
    public delegate object Manipulador(object self, object[] args);

    public static readonly Dictionary<string, Manipulador> Manipuladores = new Dictionary<string, Manipulador>();

    /// <summary>Valores guardados das propriedades estáticas ("Game.IsPaused").</summary>
    public static readonly Dictionary<string, object> Estaticos = new Dictionary<string, object>();

    /// <summary>Membros usados sem manipulador nem valor guardado: o que o mundo falso ainda não imita.</summary>
    public static readonly Dictionary<string, int> SemImitacao = new Dictionary<string, int>();

    /// <summary>Conversões a mais (ex.: número de handle pra Ped), postas pelo mundo falso.</summary>
    public static Func<object, Type, object> ConverterExtra;

    public static T Get<T>(object self, string nome, params object[] indices)
    {
        if (Manipuladores.TryGetValue(nome, out Manipulador m))
            return Converter<T>(m(self, indices));

        string curto = Curto(nome);
        if (indices.Length == 0)
        {
            if (self is __IStub s && s.__Bag.TryGetValue(curto, out object guardado))
                return Converter<T>(guardado);
            if (self == null && Estaticos.TryGetValue(nome, out object est))
                return Converter<T>(est);
        }

        Anotar(nome);
        T padrao = Padrao<T>(self, nome);
        // Objeto filho (ped.Tasks, vehicle.Doors): o mesmo da próxima vez.
        if (padrao != null && indices.Length == 0 && !(padrao is string) && padrao is __IStub && !typeof(T).IsValueType)
        {
            if (self is __IStub dono) dono.__Bag[curto] = padrao;
            else if (self == null) Estaticos[nome] = padrao;
        }
        return padrao;
    }

    public static void Set(object self, string nome, object valor, params object[] indices)
    {
        if (Manipuladores.TryGetValue("set:" + nome, out Manipulador m))
        {
            m(self, new[] { valor }.Concat(indices).ToArray());
            return;
        }

        if (indices.Length > 0)
            return;
        if (self is __IStub s)
            s.__Bag[Curto(nome)] = valor;
        else if (self == null)
            Estaticos[nome] = valor;
    }

    public static T Call<T>(object self, string nome, params object[] args)
    {
        if (Manipuladores.TryGetValue(nome, out Manipulador m))
            return Converter<T>(m(self, args));

        string curto = Curto(nome);
        switch (curto)
        {
            case "op_Equality": return Converter<T>(Iguais(args[0], args[1]));
            case "op_Inequality": return Converter<T>(!Iguais(args[0], args[1]));
            case "Equals": return Converter<T>(Iguais(self, args[0]));
            case "GetHashCode": return Converter<T>(Chave(self)?.GetHashCode() ?? 0);
            case "ToString": return Converter<T>(self?.GetType().Name ?? "");
            case "op_Implicit":
            case "op_Explicit":
                if (typeof(T) == typeof(GTA.Native.InputArgument))
                    return (T)(object)new GTA.Native.InputArgument(args[0]);
                return Converter<T>(args[0]);
        }

        Anotar(nome);
        return Padrao<T>(self, nome);
    }

    [ThreadStatic] private static object[] _saidas;

    /// <summary>Onde o manipulador põe os valores dos parâmetros out da chamada atual.</summary>
    public static object[] Saidas => _saidas;

    public static void PrepararSaidas(int n) => _saidas = new object[n];

    public static T Saida<T>(int i) => _saidas != null && i < _saidas.Length ? Converter<T>(_saidas[i]) : default;

    public static void Ctor(object self, string nome, params object[] args)
    {
        if (self is __IStub s)
            s.__Bag["__ctor"] = args;
        if (Manipuladores.TryGetValue(nome, out Manipulador m))
            m(self, args);
    }

    public static void Evento(object self, string nome, Delegate d, bool adicionar)
    {
        if (!(self is __IStub s))
            return;
        string chave = "__evento:" + Curto(nome);
        if (!s.__Bag.TryGetValue(chave, out object lista))
            s.__Bag[chave] = lista = new List<Delegate>();
        if (adicionar) ((List<Delegate>)lista).Add(d);
        else ((List<Delegate>)lista).Remove(d);
    }

    /// <summary>Os inscritos num evento ("Tick"), pra quem dispara.</summary>
    public static IReadOnlyList<Delegate> Inscritos(object self, string evento) =>
        self is __IStub s && s.__Bag.TryGetValue("__evento:" + evento, out object lista)
            ? (List<Delegate>)lista
            : (IReadOnlyList<Delegate>)Array.Empty<Delegate>();

    private static string Curto(string nome) => nome.Substring(nome.LastIndexOf('.') + 1);

    private static void Anotar(string nome)
    {
        SemImitacao.TryGetValue(nome, out int n);
        SemImitacao[nome] = n + 1;
    }

    /// <summary>Dois objetos da API são o mesmo se têm o mesmo handle (ou são o mesmo objeto).</summary>
    public static bool Iguais(object a, object b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a == null || b == null) return false;
        object ca = Chave(a), cb = Chave(b);
        return ca != null && ca.Equals(cb) && a.GetType() == b.GetType()
            || ca != null && ca.Equals(cb) && (a is GTA.Entity) && (b is GTA.Entity);
    }

    private static object Chave(object o)
    {
        if (o is __IStub s)
        {
            if (s.__Bag.TryGetValue("Handle", out object h)) return h;
            if (s.__Bag.TryGetValue("__ctor", out object c) && c is object[] arr && arr.Length == 1) return arr[0];
        }
        return null;
    }

    private static bool EhInteiro(Type t) =>
        t.IsEnum || t == typeof(int) || t == typeof(uint) || t == typeof(long) || t == typeof(ulong)
        || t == typeof(short) || t == typeof(ushort) || t == typeof(byte) || t == typeof(sbyte);

    private static object DeBits(long b, Type t) => unchecked(
        t == typeof(int) ? (object)(int)b : t == typeof(uint) ? (uint)b : t == typeof(long) ? b : t == typeof(ulong) ? (ulong)b
        : t == typeof(short) ? (short)b : t == typeof(ushort) ? (ushort)b : t == typeof(byte) ? (byte)b : (object)(sbyte)b);

    public static T Padrao<T>(object dono, string nome) => (T)Padrao(typeof(T), dono);

    public static object Padrao(Type t, object dono)
    {
        if (t == typeof(string)) return "";
        if (t.IsArray) return Array.CreateInstance(t.GetElementType(), 0);
        if (t.IsGenericType)
        {
            Type def = t.GetGenericTypeDefinition();
            if (def == typeof(IEnumerable<>) || def == typeof(IReadOnlyList<>) || def == typeof(IReadOnlyCollection<>) || def == typeof(IList<>) || def == typeof(ICollection<>))
                return Array.CreateInstance(t.GetGenericArguments()[0], 0);
        }

        // Ped, Vehicle, Blip...: ausente é null, como no jogo (CurrentVehicle a pé).
        if (typeof(GTA.PoolObject).IsAssignableFrom(t) || typeof(GTA.Player).IsAssignableFrom(t))
            return null;

        if (!t.IsAbstract && t.GetConstructor(new[] { typeof(__Marca) }) != null)
        {
            object novo = Activator.CreateInstance(t, __Marca.Valor);
            if (novo is __IStub s && dono != null) s.__Bag["__dono"] = dono;
            return novo;
        }

        return t.IsValueType ? Activator.CreateInstance(t) : null;
    }

    public static T Converter<T>(object v) => (T)Converter(v, typeof(T));

    public static object Converter(object v, Type t)
    {
        if (t == typeof(void) || t == typeof(object)) return v;
        if (v == null) return t.IsValueType ? Activator.CreateInstance(t) : (t == typeof(string) ? "" : null);
        if (t.IsInstanceOfType(v)) return v;

        if (ConverterExtra != null)
        {
            object extra = ConverterExtra(v, t);
            if (extra != null) return extra;
        }

        if (EhInteiro(t) && (EhInteiro(v.GetType()) || v is Enum))
        {
            long bits = v is ulong u ? unchecked((long)u) : Convert.ToInt64(v is Enum ? Convert.ChangeType(v, Enum.GetUnderlyingType(v.GetType())) : v, CultureInfo.InvariantCulture);
            return t.IsEnum ? Enum.ToObject(t, bits) : DeBits(bits, t);
        }

        if (t.IsEnum)
            return Enum.ToObject(t, Convert.ChangeType(v, Enum.GetUnderlyingType(t), CultureInfo.InvariantCulture));
        if (v is Enum)
            v = Convert.ChangeType(v, Enum.GetUnderlyingType(v.GetType()), CultureInfo.InvariantCulture);
        if (v is IConvertible && typeof(IConvertible).IsAssignableFrom(t))
            return Convert.ChangeType(v, t, CultureInfo.InvariantCulture);
        if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(Nullable<>))
            return Converter(v, t.GetGenericArguments()[0]);
        if (t.IsArray && v is IEnumerable lista)
        {
            var itens = lista.Cast<object>().Select(x => Converter(x, t.GetElementType())).ToArray();
            Array arr = Array.CreateInstance(t.GetElementType(), itens.Length);
            for (int i = 0; i < itens.Length; i++) arr.SetValue(itens[i], i);
            return arr;
        }
        if (t.IsGenericType && v is IEnumerable seq && typeof(IEnumerable).IsAssignableFrom(t))
        {
            Type item = t.GetGenericArguments()[0];
            var itens = seq.Cast<object>().Select(x => Converter(x, item)).ToArray();
            Array arr = Array.CreateInstance(item, itens.Length);
            for (int i = 0; i < itens.Length; i++) arr.SetValue(itens[i], i);
            if (t.IsAssignableFrom(arr.GetType())) return arr;
            if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(List<>))
                return Activator.CreateInstance(t, arr);
        }

        throw new InvalidCastException($"Mundo falso: não sei converter {v.GetType().Name} em {t.Name}.");
    }
}
