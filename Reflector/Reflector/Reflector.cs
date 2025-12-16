// <copyright file="Reflector.cs" company="Ilya Krivtsov">
// Copyright (c) Ilya Krivtsov. All rights reserved.
// </copyright>

namespace Reflector;

using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

/// <summary>
/// Filesystem entry that can calculate hash of itself:
/// hash of (filename + contents) if entry is file,
/// hash of (directory name + hash of (all files)) if entry is directory.
/// </summary>
public static class Reflector
{
    public abstract class A
    {
        protected internal abstract void AA();
    }

    public static void PrintStructure(Type type, TextWriter writer)
    {
        if (type.IsPrimitive)
        {
            writer.WriteLine("// non-classes are not supported");
        }

        writer.WriteLine($"namespace {type.Namespace}");
        writer.WriteLine("{");
        PrintClass(type, writer, 1);
        writer.WriteLine("}");
    }

    private static void PrintClass(Type type, TextWriter writer, int indentation)
    {
        void Indent() => indentation++;
        void Unindent() => indentation--;

        void WriteIndentation()
        {
            for (int i = 0; i < indentation; i++)
            {
                const string tab = "    ";
                writer.Write(tab);
            }
        }

        void WriteLineIndented(string value)
        {
            WriteIndentation();
            writer.WriteLine(value);
        }

        void WriteAccessModifiers(bool isPublic, bool isPrivate, bool isProtected, bool isInternal, bool isPrivateProtected, bool isProtectedInternal)
        {
            Debug.Assert(!(isPublic && isPrivate), "only one at a time");
            Debug.Assert(!(isPrivate && isProtected), "only one at a time");
            Debug.Assert(!(isProtected && isInternal), "only one at a time");
            Debug.Assert(!(isInternal && isPrivateProtected), "only one at a time");
            Debug.Assert(!(isPrivateProtected && isProtectedInternal), "only one at a time");

            if (isPublic)
            {
                writer.Write("public ");
            }

            if (isPrivate || isPrivateProtected)
            {
                writer.Write("private ");
            }

            if (isProtected || isProtectedInternal)
            {
                writer.Write("protected ");
            }

            if (isInternal || isProtectedInternal)
            {
                writer.Write("internal ");
            }
        }

        void WriteCommonKeywords(bool isStatic, bool isReadonly, bool isAbstract, bool isVirtual)
        {
            Debug.Assert(!(isAbstract && isStatic), "cannot be both abstract and static");
            Debug.Assert(!(isAbstract && isVirtual), "cannot be both abstract and virtual");

            if (isStatic)
            {
                writer.Write("static ");
            }

            if (isReadonly)
            {
                writer.Write("readonly ");
            }

            if (isAbstract)
            {
                writer.Write("abstract ");
            }

            if (isVirtual)
            {
                writer.Write("virtual ");
            }
        }

        void WriteFullTypeName(Type type)
        {
            writer.Write(type.FullName);
            WriteGenericArguments(type);
        }

        void WriteGenericArguments(Type type)
        {
            if (type.IsGenericType)
            {
                writer.Write($"<{string.Join(", ", type.GetGenericArguments().Select(x => x.FullName))}>");
            }
        }

        WriteIndentation();

        WriteAccessModifiers(type.IsPublic, type.IsNestedPrivate, type.IsNestedFamily, type.IsNested ? type.IsNestedFamily : type.IsNotPublic, type.IsNestedFamANDAssem, type.IsNestedFamORAssem);
        writer.Write($"class {type.Name}");
        WriteGenericArguments(type);

        var interfaces = type.GetInterfaces();
        if (type.BaseType != null || interfaces.Length != 0)
        {
            var inheritanceList = interfaces.AsEnumerable();
            if (type.BaseType != null)
            {
                inheritanceList = inheritanceList.Prepend(type.BaseType);
            }

            writer.Write($" : {string.Join(", ", inheritanceList.Select(x => x.FullName))}");
        }

        writer.WriteLine();

        WriteLineIndented("{");
        Indent();

        const BindingFlags everyAccessFlag =
            BindingFlags.Public |
            BindingFlags.NonPublic |
            BindingFlags.Static |
            BindingFlags.Instance;

        foreach (var subclass in type.GetNestedTypes(everyAccessFlag))
        {
            PrintClass(subclass, writer, indentation);
        }

        foreach (var field in type.GetFields(everyAccessFlag))
        {
            WriteIndentation();
            WriteAccessModifiers(field.IsPublic, field.IsPrivate, field.IsFamily, field.IsAssembly, field.IsFamilyAndAssembly, field.IsFamilyOrAssembly);
            WriteCommonKeywords(field.IsStatic, field.IsInitOnly, false, false);
            WriteFullTypeName(field.FieldType);
            writer.Write($" {field.Name};");
        }

        foreach (var method in type.GetMethods(everyAccessFlag))
        {
            WriteIndentation();
            WriteAccessModifiers(method.IsPublic, method.IsPrivate, method.IsFamily, method.IsAssembly, method.IsFamilyAndAssembly, method.IsFamilyOrAssembly);
            WriteCommonKeywords(method.IsStatic, false, method.IsAbstract, method.IsVirtual);
            WriteFullTypeName(method.ReturnType);
            writer.Write($" {method.Name}(");
            var parameters = method.GetParameters();
            for (int i = 0; i < parameters.Length; i++)
            {
                var param = parameters[i];
                WriteFullTypeName(param.ParameterType);
                writer.Write($" {param.Name}");
                if (i != parameters.Length - 1)
                {
                    writer.Write(", ");
                }
            }

            writer.WriteLine(") { throw null; }");
        }

        Unindent();
        WriteLineIndented("}");
    }
}
