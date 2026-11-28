#if UNITY_EDITOR
using System;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;

namespace BajoSospecha.EditorTools
{
    /// <summary>
    /// Pequeño ayudante para armar grafos de Visual Scripting desde el editor.
    /// Solo se usa para GENERAR los assets; toda la lógica del juego vive en los grafos.
    /// </summary>
    public sealed class VSGraph
    {
        public readonly FlowGraph Graph = new FlowGraph();

        private float x;
        private float y;
        private const float ColumnWidth = 260f;
        private const float RowHeight = 190f;

        // ---------- Layout ----------
        /// <summary>Empieza una nueva fila (un "bloque" de lógica) en el lienzo.</summary>
        public void Row()
        {
            x = 0f;
            y += RowHeight;
        }

        public T Add<T>(T unit) where T : IUnit
        {
            unit.position = new Vector2(x, y);
            x += ColumnWidth;
            Graph.units.Add(unit);
            return unit;
        }

        // ---------- Conexiones ----------
        public static void Link(ControlOutput from, ControlInput to) => from.ConnectToValid(to);
        public static void Pipe(ValueOutput from, ValueInput to) => from.ConnectToValid(to);

        public static void SetDefault(ValueInput port, object value) => port.unit.defaultValues[port.key] = value;

        /// <summary>Conecta un valor a un puerto; si es un valor literal lo deja como valor por defecto.</summary>
        public static void In(ValueInput port, object valueOrOutput)
        {
            if (valueOrOutput is ValueOutput output) Pipe(output, port);
            else SetDefault(port, valueOrOutput);
        }

        // ---------- Eventos ----------
        public Unity.VisualScripting.Update OnUpdate() => Add(new Unity.VisualScripting.Update());
        public Start OnStart() => Add(new Start());

        // ---------- Variables ----------
        public ValueOutput Get(string name, VariableKind kind = VariableKind.Scene)
        {
            GetVariable unit = new GetVariable { kind = kind };
            Add(unit);
            SetDefault(unit.name, name);
            return unit.value;
        }

        /// <summary>Crea un nodo Set Variable; devuelve el nodo para encadenar el flujo.</summary>
        public SetVariable Set(string name, object value, VariableKind kind = VariableKind.Scene)
        {
            SetVariable unit = new SetVariable { kind = kind };
            Add(unit);
            SetDefault(unit.name, name);
            In(unit.input, value);
            return unit;
        }

        // ---------- Literales ----------
        public ValueOutput Lit<T>(T value) => Add(new Literal(typeof(T), value)).output;
        public ValueOutput Self() => Add(new This()).self;

        // ---------- Miembros (C# / Unity API) ----------
        public InvokeMember Invoke(Type type, string method, Type[] parameters, object target = null, params object[] args)
        {
            InvokeMember unit = Add(new InvokeMember(new Member(type, method, parameters)));
            if (target != null && unit.target != null) In(unit.target, target);
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] != null) In(unit.inputParameters[i], args[i]);
            }
            return unit;
        }

        public ValueOutput Call(Type type, string method, Type[] parameters, object target = null, params object[] args)
        {
            return Invoke(type, method, parameters, target, args).result;
        }

        public ValueOutput GetM(Type type, string member, object target = null)
        {
            GetMember unit = Add(new GetMember(new Member(type, member)));
            if (target != null && unit.target != null) In(unit.target, target);
            return unit.value;
        }

        public SetMember SetM(Type type, string member, object value, object target = null)
        {
            SetMember unit = Add(new SetMember(new Member(type, member)));
            if (target != null && unit.target != null) In(unit.target, target);
            In(unit.input, value);
            return unit;
        }

        // ---------- Matemática ----------
        public ValueOutput Sum(object a, object b)
        {
            ScalarSum unit = Add(new ScalarSum());
            In(unit.multiInputs[0], a);
            In(unit.multiInputs[1], b);
            return unit.sum;
        }

        public ValueOutput Sub(object a, object b)
        {
            ScalarSubtract unit = Add(new ScalarSubtract());
            In(unit.minuend, a);
            In(unit.subtrahend, b);
            return unit.difference;
        }

        public ValueOutput Mul(object a, object b)
        {
            ScalarMultiply unit = Add(new ScalarMultiply());
            In(unit.a, a);
            In(unit.b, b);
            return unit.product;
        }

        public ValueOutput Div(object a, object b)
        {
            ScalarDivide unit = Add(new ScalarDivide());
            In(unit.dividend, a);
            In(unit.divisor, b);
            return unit.quotient;
        }

        public ValueOutput Mod(object a, object b)
        {
            ScalarModulo unit = Add(new ScalarModulo());
            In(unit.dividend, a);
            In(unit.divisor, b);
            return unit.remainder;
        }

        private static readonly Type F = typeof(float);
        public ValueOutput Min(object a, object b) => Call(typeof(Mathf), nameof(Mathf.Min), new[] { F, F }, null, a, b);
        public ValueOutput Max(object a, object b) => Call(typeof(Mathf), nameof(Mathf.Max), new[] { F, F }, null, a, b);
        public ValueOutput Clamp(object v, object min, object max) => Call(typeof(Mathf), nameof(Mathf.Clamp), new[] { F, F, F }, null, v, min, max);
        public ValueOutput DeltaTime() => GetM(typeof(Time), nameof(Time.deltaTime));
        public ValueOutput TimeNow() => GetM(typeof(Time), nameof(Time.time));

        // ---------- Lógica ----------
        public ValueOutput Gt(object a, object b) { Greater u = Add(new Greater()); In(u.a, a); In(u.b, b); return u.comparison; }
        public ValueOutput Ge(object a, object b) { GreaterOrEqual u = Add(new GreaterOrEqual()); In(u.a, a); In(u.b, b); return u.comparison; }
        public ValueOutput Lt(object a, object b) { Less u = Add(new Less()); In(u.a, a); In(u.b, b); return u.comparison; }
        public ValueOutput Le(object a, object b) { LessOrEqual u = Add(new LessOrEqual()); In(u.a, a); In(u.b, b); return u.comparison; }

        public ValueOutput Eq(object a, object b, bool numeric = true)
        {
            Equal u = new Equal { numeric = numeric };
            Add(u); In(u.a, a); In(u.b, b);
            return u.comparison;
        }

        public ValueOutput Neq(object a, object b, bool numeric = true)
        {
            NotEqual u = new NotEqual { numeric = numeric };
            Add(u); In(u.a, a); In(u.b, b);
            return u.comparison;
        }

        public ValueOutput And(object a, object b) { Unity.VisualScripting.And u = Add(new Unity.VisualScripting.And()); In(u.a, a); In(u.b, b); return u.result; }
        public ValueOutput Or(object a, object b) { Unity.VisualScripting.Or u = Add(new Unity.VisualScripting.Or()); In(u.a, a); In(u.b, b); return u.result; }
        public ValueOutput Not(object a) { Negate u = Add(new Negate()); In(u.input, a); return u.output; }

        public ValueOutput Select(object condition, object ifTrue, object ifFalse)
        {
            SelectUnit u = Add(new SelectUnit());
            In(u.condition, condition);
            In(u.ifTrue, ifTrue);
            In(u.ifFalse, ifFalse);
            return u.selection;
        }

        // ---------- Flujo ----------
        public If If(object condition)
        {
            If u = Add(new If());
            In(u.condition, condition);
            return u;
        }

        public Sequence Seq(int outputs)
        {
            return Add(new Sequence { outputCount = outputs });
        }

        // ---------- Guardar ----------
        public ScriptGraphAsset Save(string path, string title)
        {
            ScriptGraphAsset asset = AssetDatabase.LoadAssetAtPath<ScriptGraphAsset>(path);
            bool isNew = asset == null;
            if (isNew) asset = ScriptableObject.CreateInstance<ScriptGraphAsset>();

            Graph.title = title;
            asset.graph = Graph;

            if (isNew) AssetDatabase.CreateAsset(asset, path);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        public static ScriptMachine Attach(GameObject target, ScriptGraphAsset asset)
        {
            ScriptMachine machine = target.GetComponent<ScriptMachine>();
            if (machine == null) machine = target.AddComponent<ScriptMachine>();
            machine.nest.source = GraphSource.Macro;
            machine.nest.macro = asset;
            return machine;
        }
    }
}
#endif
