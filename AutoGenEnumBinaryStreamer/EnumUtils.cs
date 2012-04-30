using System;
using Contracts = System.Diagnostics.Contracts;
using Contract = System.Diagnostics.Contracts.Contract;

namespace KSoft
{
	internal static class EnumUtils
	{
		/// <summary>Name of the internal member used to represent an enum's integral value</summary>
		/// <remarks>.NET uses this for the name...not sure if Mono or other implementations do as well</remarks>
		public const string kMemberName = "value__";

		#region Underlying Type support utils
		/// <summary>TypeCodes for supported underlying types</summary>
		public static readonly TypeCode[] kSupportedTypeCodes = {
			TypeCode.SByte,	TypeCode.Byte,
			TypeCode.Int16,	TypeCode.UInt16,
			TypeCode.Int32, TypeCode.UInt32,
			TypeCode.Int64, TypeCode.UInt64,
		};
		/// <summary>Types for supported underlying types</summary>
		public static readonly Type[] kSupportedTypes = {
			typeof(SByte), typeof(Byte),
			typeof(Int16), typeof(UInt16),
			typeof(Int32), typeof(UInt32),
			typeof(Int64), typeof(UInt64),
		};

		/// <summary>Is the TypeCode a supported underlying type?</summary>
		/// <param name="c"></param>
		/// <returns></returns>
		public static bool TypeIsSupported(TypeCode c)
		{
			switch (c)
			{
				case TypeCode.SByte:	case TypeCode.Byte:
				case TypeCode.Int16:	case TypeCode.UInt16:
				case TypeCode.Int32:	case TypeCode.UInt32:
				case TypeCode.Int64:	case TypeCode.UInt64:
					return true;

				default: return false;
			}
		}

		/// <summary>Assert the properties of an enum type are valid for any Enum Utils code</summary>
		/// <param name="kEnumType">Enum type in question</param>
		/// <param name="kUnderlyingType">Optional. <paramref name="kEnumType"/>'s underlying type</param>
		/// <remarks>If <paramref name="kUnderlyingType"/> is null, we use the type info found in <paramref name="kEnumType"/></remarks>
		/// <exception cref="NotSupportedException">Thrown when the underlying type is unsupported</exception>
		public static void AssertUnderlyingTypeIsSupported(Type kEnumType, Type kUnderlyingType)
		{
			Contract.Requires<ArgumentNullException>(kEnumType != null);

			if (kUnderlyingType == null) kUnderlyingType = kEnumType.GetEnumUnderlyingType();

			switch (Type.GetTypeCode(kUnderlyingType))
			{
				case TypeCode.SByte:	case TypeCode.Byte:
				case TypeCode.Int16:	case TypeCode.UInt16:
				case TypeCode.Int32:	case TypeCode.UInt32:
				case TypeCode.Int64:	case TypeCode.UInt64:
					break;

				default:
					var message =
						string.Format("The underlying type of the type parameter {0} is {1}. " +
									  "Enum Utils only supports Enums with underlying type of " +
									  "SByte, Byte, Int16, UInt16, Int32, UInt32, Int64, or UInt64.",
									  kEnumType, kUnderlyingType);
					throw new NotSupportedException(message);
			}
		}
		#endregion

		/// <summary>Assert the properties of a type are that of an Enum</summary>
		/// <param name="the_type">Type in question</param>
		/// <exception cref="NotSupportedException">Thrown when <paramref name="the_type"/> is not an Enum</exception>
		public static void AssertTypeIsEnum(Type the_type)
		{
			Contract.Requires<ArgumentNullException>(the_type != null);

			if (the_type.IsEnum) return;

			var message = string.Format("The type parameter {0} is not an Enum. Enum Utils supports Enums only.",
							  the_type);
			throw new NotSupportedException(message);
		}
	};
}