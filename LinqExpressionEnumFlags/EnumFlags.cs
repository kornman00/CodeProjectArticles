using System;
using System.Collections.Generic;
using System.Reflection;
using Contracts = System.Diagnostics.Contracts;
using Contract = System.Diagnostics.Contracts.Contract;
using Expr = System.Linq.Expressions.Expression;
using ExprParam = System.Linq.Expressions.ParameterExpression;

using EnumUtils = KSoft.Reflection.EnumUtils;

namespace KSoft
{
	public static class EnumBits<TEnum>
		where TEnum : struct
	{
		#region Signatures
		public delegate TEnum ModifyDelegate(TEnum value, TEnum flags);
		public delegate void ModifyByRefDelegate(ref TEnum value, TEnum flags);

		public delegate TEnum ModifyCondDelegate(bool add_or_remove, TEnum value, TEnum flags);
		public delegate void ModifyByRefCondDelegate(bool add_or_remove, ref TEnum value, TEnum flags);

		public delegate bool ReadDelegate(TEnum value, TEnum flags);
		#endregion

		/// <summary>Enum type we're bit-manipulating</summary>
		static readonly Type kEnumType;
		static readonly Type kEnumTypeByRef;
		/// <summary><see cref="kEnumType"/>'s integer type used to represent its raw value</summary>
		static readonly Type kUnderlyingType;

		// http://stackoverflow.com/a/4924516/444977
		static readonly System.Linq.Expressions.LabelTarget kRetTarget;
		static readonly System.Linq.Expressions.LabelExpression kRetLabel;

		#region Impl delegates
		static readonly ModifyDelegate kAddFlags;
		static readonly ModifyByRefDelegate kAddFlagsByRef;

		static readonly ModifyDelegate kRemoveFlags;
		static readonly ModifyByRefDelegate kRemoveFlagsByRef;

		static readonly ModifyCondDelegate kModifyFlags;
		static readonly ModifyByRefCondDelegate kModifyFlagsByRef;

		static readonly ReadDelegate kTestFlags;


		static readonly ModifyDelegate kAddFlagsV2;
		static readonly ModifyByRefDelegate kAddFlagsByRefV2;

		static readonly ModifyDelegate kRemoveFlagsV2;
		static readonly ModifyByRefDelegate kRemoveFlagsByRefV2;

		static readonly ModifyCondDelegate kModifyFlagsV2;
		static readonly ModifyByRefCondDelegate kModifyFlagsByRefV2;

		static readonly ReadDelegate kTestFlagsV2;
		#endregion

		/// <summary>Initializes the <see cref="EnumBits{TEnum}"/> class by generating the needed methods</summary>
		static EnumBits()
		{
			kEnumType = typeof(TEnum);
			kEnumTypeByRef = kEnumType.MakeByRefType();
			kUnderlyingType = Enum.GetUnderlyingType(kEnumType);

			EnumUtils.AssertTypeIsFlagsEnum(kEnumType);
			EnumUtils.AssertUnderlyingTypeIsSupported(kEnumType, kUnderlyingType);

			kRetTarget = Expr.Label(kEnumType);
			kRetLabel = Expr.Label(kRetTarget, Expr.Default(kEnumType));

			kAddFlags = GenerateAddFlagsMethod();
			kAddFlagsByRef = GenerateAddFlagsMethodByRef();

			kRemoveFlags = GenerateRemoveFlagsMethod();
			kRemoveFlagsByRef = GenerateRemoveFlagsMethodByRef();

			kModifyFlags = GenerateModifyFlagsMethod();
			kModifyFlagsByRef = GenerateModifyFlagsMethodByRef();

			kTestFlags = GenerateTestFlagsMethod();


			kAddFlagsV2 = GenerateAddFlagsMethodV2();
			kAddFlagsByRefV2 = GenerateAddFlagsMethodByRefV2();

			kRemoveFlagsV2 = GenerateRemoveFlagsMethodV2();
			kRemoveFlagsByRefV2 = GenerateRemoveFlagsMethodByRefV2();

			kModifyFlagsV2 = GenerateModifyFlagsMethodV2();
			kModifyFlagsByRefV2 = GenerateModifyFlagsMethodByRefV2();

			kTestFlagsV2 = GenerateTestFlagsMethodV2();
		}

		#region Method generators
		static ExprParam GenerateParamValue(bool by_ref)
		{
			return Expr.Parameter(by_ref ? kEnumTypeByRef : kEnumType, "value");	// [ref] TEnum value
		}
		static ExprParam GenerateParamFlags()
		{
			return Expr.Parameter(kEnumType, "flags");								// TEnum flags
		}
		static ExprParam GenerateParamAddOrRemove()
		{
			return Expr.Parameter(typeof(bool), "add_or_remove");					// bool add_or_remove
		}

		// Note: Both AndAssign and OrAssign were added in .NET 4 (their sans Assign counterparts are 3.5)
		// However, they're not supported by the Portable Class Library
		// Also, GotoExpression was added in .NET 4 (and is unsupported by PCL), but we use it anyway...

		// The binary operator Or is not defined for the types 'TEnum' and 'TEnum'.

		static Expr GenerateAddFlagsGuts(ExprParam param_v, ExprParam param_f)
		{
			var v_as_int = Expr.Convert(param_v, kUnderlyingType);					// integer v = (integer)value
			var f_as_int = Expr.Convert(param_f, kUnderlyingType);					// integer f = (integer)flags

			return Expr.Convert(Expr.Or(v_as_int, f_as_int), kEnumType);			// (TEnum)(v | f)
		}
		static Expr GenerateRemoveFlagsGuts(ExprParam param_v, ExprParam param_f)
		{
			var v_as_int = Expr.Convert(param_v, kUnderlyingType);					// integer v = (integer)value
			var f_as_int = Expr.Convert(param_f, kUnderlyingType);					// integer f = (integer)flags

			var f_complement = Expr.Not(f_as_int);									// ~f

			return Expr.Convert(Expr.And(v_as_int, f_complement), kEnumType);		// (TEnum)(v & ~f)
		}
		static Expr GenerateModifyFlagsGuts(ExprParam param_v, ExprParam param_f, ExprParam param_cond)
		{
			return Expr.Condition(param_cond,
				GenerateAddFlagsGuts(param_v, param_f),
				GenerateRemoveFlagsGuts(param_v, param_f));
		}

		static Expr GenerateAddFlagsGutsV2(ExprParam param_v, ExprParam param_f)
		{
			var param_v_member=Expr.PropertyOrField(param_v, EnumUtils.kMemberName);// value.value__
			var param_f_member=Expr.PropertyOrField(param_f, EnumUtils.kMemberName);// flags.value__

			return Expr.OrAssign(param_v_member, param_f_member);					// value.value__ |= flags.value__
		}
		static Expr GenerateRemoveFlagsGutsV2(ExprParam param_v, ExprParam param_f)
		{
			var param_v_member=Expr.PropertyOrField(param_v, EnumUtils.kMemberName);// value.value__
			var param_f_member=Expr.PropertyOrField(param_f, EnumUtils.kMemberName);// flags.value__

			var f_complement = Expr.Not(param_f_member);							// ~flags.value__

			return Expr.AndAssign(param_v_member, f_complement);					// value.value__ &= ~flags.value__
		}
		static Expr GenerateModifyFlagsGutsV2(ExprParam param_v, ExprParam param_f, ExprParam param_cond)
		{
			return Expr.Condition(param_cond,
				GenerateAddFlagsGutsV2(param_v, param_f),
				GenerateRemoveFlagsGutsV2(param_v, param_f));
		}

		static ModifyDelegate GenerateAddFlagsMethod()
		{
			//////////////////////////////////////////////////////////////////////////
			// Define the generated method's parameters
			var param_v = GenerateParamValue(false);
			var param_f = GenerateParamFlags();

			//////////////////////////////////////////////////////////////////////////
			// return value | flags
			var ret_exp = Expr.Return(kRetTarget, GenerateAddFlagsGuts(param_v, param_f), kEnumType);
			var ret = Expr.Block(ret_exp, kRetLabel);

			//////////////////////////////////////////////////////////////////////////
			// Generate a method based on the expression tree we've built
			var lambda = Expr.Lambda<ModifyDelegate>(ret, param_v, param_f);
			return lambda.Compile();
		}
		static ModifyByRefDelegate GenerateAddFlagsMethodByRef()
		{
			//////////////////////////////////////////////////////////////////////////
			// Define the generated method's parameters
			var param_v = GenerateParamValue(true);
			var param_f = GenerateParamFlags();

			//////////////////////////////////////////////////////////////////////////
			// value = value | flags
			var assign = Expr.Assign(param_v, GenerateAddFlagsGuts(param_v, param_f));

			//////////////////////////////////////////////////////////////////////////
			// Generate a method based on the expression tree we've built
			var lambda = Expr.Lambda<ModifyByRefDelegate>(assign, param_v, param_f);
			return lambda.Compile();
		}

		static ModifyDelegate GenerateRemoveFlagsMethod()
		{
			//////////////////////////////////////////////////////////////////////////
			// Define the generated method's parameters
			var param_v = GenerateParamValue(false);
			var param_f = GenerateParamFlags();

			//////////////////////////////////////////////////////////////////////////
			// return value & flags
			var ret_exp = Expr.Return(kRetTarget, GenerateRemoveFlagsGuts(param_v, param_f), kEnumType);
			var ret = Expr.Block(ret_exp, kRetLabel);

			//////////////////////////////////////////////////////////////////////////
			// Generate a method based on the expression tree we've built
			var lambda = Expr.Lambda<ModifyDelegate>(ret, param_v, param_f);
			return lambda.Compile();
		}
		static ModifyByRefDelegate GenerateRemoveFlagsMethodByRef()
		{
			//////////////////////////////////////////////////////////////////////////
			// Define the generated method's parameters
			var param_v = GenerateParamValue(true);
			var param_f = GenerateParamFlags();

			//////////////////////////////////////////////////////////////////////////
			// value = value & flags
			var assign = Expr.Assign(param_v, GenerateRemoveFlagsGuts(param_v, param_f));

			//////////////////////////////////////////////////////////////////////////
			// Generate a method based on the expression tree we've built
			var lambda = Expr.Lambda<ModifyByRefDelegate>(assign, param_v, param_f);
			return lambda.Compile();
		}

		static ModifyCondDelegate GenerateModifyFlagsMethod()
		{
			//////////////////////////////////////////////////////////////////////////
			// Define the generated method's parameters
			var param_v = GenerateParamValue(false);
			var param_f = GenerateParamFlags();
			var param_c = GenerateParamAddOrRemove();

			//////////////////////////////////////////////////////////////////////////
			// return value & flags
			var ret_exp = Expr.Return(kRetTarget, GenerateModifyFlagsGuts(param_v, param_f, param_c), kEnumType);
			var ret = Expr.Block(ret_exp, kRetLabel);

			//////////////////////////////////////////////////////////////////////////
			// Generate a method based on the expression tree we've built
			var lambda = Expr.Lambda<ModifyCondDelegate>(ret, param_c, param_v, param_f);
			return lambda.Compile();
		}
		static ModifyByRefCondDelegate GenerateModifyFlagsMethodByRef()
		{
			//////////////////////////////////////////////////////////////////////////
			// Define the generated method's parameters
			var param_v = GenerateParamValue(true);
			var param_f = GenerateParamFlags();
			var param_c = GenerateParamAddOrRemove();

			//////////////////////////////////////////////////////////////////////////
			// return value & flags
			var assign = Expr.Assign(param_v, GenerateModifyFlagsGuts(param_v, param_f, param_c));

			//////////////////////////////////////////////////////////////////////////
			// Generate a method based on the expression tree we've built
			var lambda = Expr.Lambda<ModifyByRefCondDelegate>(assign, param_c, param_v, param_f);
			return lambda.Compile();
		}

		static ReadDelegate GenerateTestFlagsMethod()
		{
			//////////////////////////////////////////////////////////////////////////
			// Define the generated method's parameters and return constructs
			var param_v = GenerateParamValue(false);
			var param_f = GenerateParamFlags();
			var bool_type = typeof(bool);
			var ret_tgt = Expr.Label(bool_type);
			var ret_lbl = Expr.Label(ret_tgt, Expr.Default(bool_type));

			//////////////////////////////////////////////////////////////////////////
			// return (value & flags) == flags
			var v_as_int = Expr.Convert(param_v, kUnderlyingType);
			var f_as_int = Expr.Convert(param_f, kUnderlyingType);

			var and = Expr.Convert(Expr.And(v_as_int, f_as_int), kEnumType);
			var equ = Expr.Equal(and, param_f);
			var ret_exp = Expr.Return(ret_tgt, equ);
			var ret = Expr.Block(ret_exp, ret_lbl);

			//////////////////////////////////////////////////////////////////////////
			// Generate a method based on the expression tree we've built
			var lambda = Expr.Lambda<ReadDelegate>(ret, param_v, param_f);
			return lambda.Compile();
		}

		#region V2
		static ModifyDelegate GenerateAddFlagsMethodV2()
		{
			//////////////////////////////////////////////////////////////////////////
			// Define the generated method's parameters
			var param_v = GenerateParamValue(false);
			var param_f = GenerateParamFlags();

			//////////////////////////////////////////////////////////////////////////
			// return value | flags
			var ret_exp = Expr.Return(kRetTarget, param_v, kEnumType);
			var ret = Expr.Block(GenerateAddFlagsGutsV2(param_v, param_f),
				ret_exp, kRetLabel);

			//////////////////////////////////////////////////////////////////////////
			// Generate a method based on the expression tree we've built
			var lambda = Expr.Lambda<ModifyDelegate>(ret, param_v, param_f);
			return lambda.Compile();
		}
		static ModifyByRefDelegate GenerateAddFlagsMethodByRefV2()
		{
			//////////////////////////////////////////////////////////////////////////
			// Define the generated method's parameters
			var param_v = GenerateParamValue(true);
			var param_f = GenerateParamFlags();

			//////////////////////////////////////////////////////////////////////////
			// value = value | flags
			var assign = GenerateAddFlagsGutsV2(param_v, param_f);

			//////////////////////////////////////////////////////////////////////////
			// Generate a method based on the expression tree we've built
			var lambda = Expr.Lambda<ModifyByRefDelegate>(assign, param_v, param_f);
			return lambda.Compile();
		}

		static ModifyDelegate GenerateRemoveFlagsMethodV2()
		{
			//////////////////////////////////////////////////////////////////////////
			// Define the generated method's parameters
			var param_v = GenerateParamValue(false);
			var param_f = GenerateParamFlags();

			//////////////////////////////////////////////////////////////////////////
			// return value & flags
			var ret_exp = Expr.Return(kRetTarget, param_v, kEnumType);
			var ret = Expr.Block(GenerateRemoveFlagsGutsV2(param_v, param_f),
				ret_exp, kRetLabel);

			//////////////////////////////////////////////////////////////////////////
			// Generate a method based on the expression tree we've built
			var lambda = Expr.Lambda<ModifyDelegate>(ret, param_v, param_f);
			return lambda.Compile();
		}
		static ModifyByRefDelegate GenerateRemoveFlagsMethodByRefV2()
		{
			//////////////////////////////////////////////////////////////////////////
			// Define the generated method's parameters
			var param_v = GenerateParamValue(true);
			var param_f = GenerateParamFlags();

			//////////////////////////////////////////////////////////////////////////
			// value = value & flags
			var assign = GenerateRemoveFlagsGutsV2(param_v, param_f);

			//////////////////////////////////////////////////////////////////////////
			// Generate a method based on the expression tree we've built
			var lambda = Expr.Lambda<ModifyByRefDelegate>(assign, param_v, param_f);
			return lambda.Compile();
		}

		static ModifyCondDelegate GenerateModifyFlagsMethodV2()
		{
			//////////////////////////////////////////////////////////////////////////
			// Define the generated method's parameters
			var param_v = GenerateParamValue(false);
			var param_f = GenerateParamFlags();
			var param_c = GenerateParamAddOrRemove();

			//////////////////////////////////////////////////////////////////////////
			// return value & flags
			var ret_exp = Expr.Return(kRetTarget, param_v, kEnumType);
			var ret = Expr.Block(GenerateModifyFlagsGutsV2(param_v, param_f, param_c),
				ret_exp, kRetLabel);

			//////////////////////////////////////////////////////////////////////////
			// Generate a method based on the expression tree we've built
			var lambda = Expr.Lambda<ModifyCondDelegate>(ret, param_c, param_v, param_f);
			return lambda.Compile();
		}
		static ModifyByRefCondDelegate GenerateModifyFlagsMethodByRefV2()
		{
			//////////////////////////////////////////////////////////////////////////
			// Define the generated method's parameters
			var param_v = GenerateParamValue(true);
			var param_f = GenerateParamFlags();
			var param_c = GenerateParamAddOrRemove();

			//////////////////////////////////////////////////////////////////////////
			// return value & flags
			var assign = GenerateModifyFlagsGutsV2(param_v, param_f, param_c);

			//////////////////////////////////////////////////////////////////////////
			// Generate a method based on the expression tree we've built
			var lambda = Expr.Lambda<ModifyByRefCondDelegate>(assign, param_c, param_v, param_f);
			return lambda.Compile();
		}

		static ReadDelegate GenerateTestFlagsMethodV2()
		{
			//////////////////////////////////////////////////////////////////////////
			// Define the generated method's parameters and return constructs
			var param_v = GenerateParamValue(false);
			var param_f = GenerateParamFlags();
			var bool_type = typeof(bool);
			var ret_tgt = Expr.Label(bool_type);
			var ret_lbl = Expr.Label(ret_tgt, Expr.Default(bool_type));

			//////////////////////////////////////////////////////////////////////////
			// return (value & flags) == flags
			var param_v_member = Expr.PropertyOrField(param_v, EnumUtils.kMemberName);
			var param_f_member = Expr.PropertyOrField(param_f, EnumUtils.kMemberName);

			var and = Expr.And(param_v_member, param_f_member);
			var equ = Expr.Equal(and, param_f_member);
			var ret_exp = Expr.Return(ret_tgt, equ);
			var ret = Expr.Block(ret_exp, ret_lbl);

			//////////////////////////////////////////////////////////////////////////
			// Generate a method based on the expression tree we've built
			var lambda = Expr.Lambda<ReadDelegate>(ret, param_v, param_f);
			return lambda.Compile();
		}
		#endregion
		#endregion

		#region Static interface
		public static TEnum AddFlags(TEnum value, TEnum flags) { return kAddFlags(value, flags); }
		public static void AddFlags(ref TEnum value, TEnum flags) { kAddFlagsByRef(ref value, flags); }

		public static TEnum RemoveFlags(TEnum value, TEnum flags) { return kRemoveFlags(value, flags); }
		public static void RemoveFlags(ref TEnum value, TEnum flags) { kRemoveFlagsByRef(ref value, flags); }

		public static TEnum ModifyFlags(bool add_or_remove, TEnum value, TEnum flags) { return kModifyFlags(add_or_remove, value, flags); }
		public static void ModifyFlags(bool add_or_remove, ref TEnum value, TEnum flags) { kModifyFlagsByRef(add_or_remove, ref value, flags); }

		public static bool TestFlags(TEnum value, TEnum flags) { return kTestFlags(value, flags); }


		public static TEnum AddFlagsV2(TEnum value, TEnum flags) { return kAddFlagsV2(value, flags); }
		public static void AddFlagsV2(ref TEnum value, TEnum flags) { kAddFlagsByRefV2(ref value, flags); }

		public static TEnum RemoveFlagsV2(TEnum value, TEnum flags) { return kRemoveFlagsV2(value, flags); }
		public static void RemoveFlagsV2(ref TEnum value, TEnum flags) { kRemoveFlagsByRefV2(ref value, flags); }

		public static TEnum ModifyFlagsV2(bool add_or_remove, TEnum value, TEnum flags) { return kModifyFlagsV2(add_or_remove, value, flags); }
		public static void ModifyFlagsV2(bool add_or_remove, ref TEnum value, TEnum flags) { kModifyFlagsByRefV2(add_or_remove, ref value, flags); }

		public static bool TestFlagsV2(TEnum value, TEnum flags) { return kTestFlagsV2(value, flags); }
		#endregion
	};
}