using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Contracts = System.Diagnostics.Contracts;
using Contract = System.Diagnostics.Contracts.Contract;
using Expr = System.Linq.Expressions.Expression;

namespace KSoft
{
	/// <summary>Don't use me unless you're <see cref="EnumBinaryStreamer{TEnum,TStreamType}"/>. I am a util class</summary>
	public abstract class EnumBinaryStreamerBase
	{
		protected static readonly Type kBinaryReaderType;
		protected static readonly Type kBinaryWriterType;

		#region Stream Methods
		// I could have made this readonly as well, but then I would have to move the init code from InitializeMethodDictionaries to the cctor
		static Dictionary<TypeCode, MethodInfo> kReadMethods, kWriteMethods;

		/// <summary>Initialize <see cref="kReadMethods"/> with the read methods for the supported underlying enum types <see cref="EnumUtils.kSupportedTypeCodes"/></summary>
		static void InitializeReadMethods()
		{
			var methods = kBinaryReaderType.GetMethods();
			foreach (TypeCode c in EnumUtils.kSupportedTypeCodes)
			{
				var mi = kBinaryReaderType.GetMethod("Read" + c.ToString());
				kReadMethods.Add(c, mi);
			}
		}
		/// <summary>Initialize <see cref="kWriteMethods"/> with the read methods for the supported underlying enum types <see cref="EnumUtils.kSupportedTypeCodes"/></summary>
		static void InitializeWriteMethods()
		{
			var methods = kBinaryWriterType.GetMethods();
			// Avoid having to allocate a new array every iteration
			Type[] types = new Type[] { null };
			foreach (Type t in EnumUtils.kSupportedTypes)
			{
				types[0] = t;

				// GetMethod doesn't have a params overload :(
				var mi = kBinaryWriterType.GetMethod("Write", types);
				kWriteMethods.Add(Type.GetTypeCode(t), mi);
			}
		}

		static void InitializeMethodDictionaries()
		{
			int capacity = EnumUtils.kSupportedTypeCodes.Length;

			// NOTE: The EnumComparer<TypeCode> may not be needed for .NET 4 environments:
			// http://www.codeproject.com/Messages/3968802/Re-What-about-Net-4-0.aspx
			kReadMethods = new Dictionary<TypeCode, MethodInfo>(capacity, EnumComparer<TypeCode>.Instance);
			kWriteMethods = new Dictionary<TypeCode, MethodInfo>(capacity, EnumComparer<TypeCode>.Instance);

			InitializeReadMethods();
			InitializeWriteMethods();
		}
		#endregion

		static EnumBinaryStreamerBase()
		{
			kBinaryReaderType = typeof(BinaryReader);
			kBinaryWriterType = typeof(BinaryWriter);

			InitializeMethodDictionaries();
		}

		/// <summary>Utility for instant look-up of a type's read/write methods</summary>
		/// <typeparam name="TStreamType">Integer-type</typeparam>
		/// <remarks>
		/// Why did I make a static generic class just for this? It feels clean and 
		/// http://stackoverflow.com/questions/686630/static-generic-class-as-dictionary/686689#686689
		/// </remarks>
		internal protected static class StreamType<TStreamType>
			where TStreamType : struct
		{
			/// <summary><typeparamref name="TStreamType"/>'s Read method in <see cref="BinaryReader"/></summary>
			public static readonly MethodInfo kRead;
			/// <summary><typeparamref name="TStreamType"/>'s Write method in <see cref="BinaryWriter"/></summary>
			public static readonly MethodInfo kWrite;

			static StreamType()
			{
				TypeCode c = Type.GetTypeCode(typeof(TStreamType));

				kRead = kReadMethods[c];
				kWrite = kWriteMethods[c];
			}
		};
	};

	#region IEnumBinaryStreamer
	/// <summary>
	/// Interface for using an <see cref="EnumBinaryStreamer{TEnum,TStreamType}"/>'s functionality via an instance object
	/// </summary>
	/// <typeparam name="TEnum">Enum type to stream</typeparam>
	/// <typeparam name="TStreamType">Integer-type to stream the enum value as</typeparam>
	[Contracts.ContractClass(typeof(IEnumBinaryStreamerContract<,>))]
	public interface IEnumBinaryStreamer<TEnum, TStreamType>
		where TEnum : struct
		where TStreamType : struct
	{
		/// <summary>Stream a <typeparamref name="TEnum"/> value from a <see cref="BinaryReader"/></summary>
		/// <param name="s">Reader we're streaming from</param>
		/// <returns>Value read from the stream</returns>
		TEnum Read(BinaryReader s);
		/// <summary>Stream a <typeparamref name="TEnum"/> value from a <see cref="BinaryReader"/></summary>
		/// <param name="s">Reader we're streaming from</param>
		/// <param name="value">Value read from the stream</param>
		void Read(BinaryReader s, out TEnum value);

		/// <summary>Stream a <typeparamref name="TEnum"/> value to a <see cref="BinaryWriter"/></summary>
		/// <param name="s">Writer we're streaming to</param>
		/// <param name="value"></param>
		void Write(BinaryWriter s, TEnum value);
	};
	[Contracts.ContractClassFor(typeof(IEnumBinaryStreamer<,>))]
	abstract class IEnumBinaryStreamerContract<TEnum, TStreamType> : IEnumBinaryStreamer<TEnum, TStreamType>
		where TEnum : struct
		where TStreamType : struct
	{
		public TEnum Read(BinaryReader s)
		{
			Contract.Requires<ArgumentNullException>(s != null);

			throw new NotImplementedException();
		}
		public void Read(BinaryReader s, out TEnum value)
		{
			Contract.Requires<ArgumentNullException>(s != null);

			throw new NotImplementedException();
		}
		public void Write(BinaryWriter s, TEnum value)
		{
			Contract.Requires<ArgumentNullException>(s != null);

			throw new NotImplementedException();
		}
	};
	#endregion

	/// <summary>Utility for auto-generating methods for streaming enum types to/from binary streams</summary>
	/// <typeparam name="TEnum">Enum type to stream</typeparam>
	/// <typeparam name="TStreamType">Integer-type to stream the enum value as</typeparam>
	public sealed class EnumBinaryStreamer<TEnum, TStreamType> : EnumBinaryStreamerBase, IEnumBinaryStreamer<TEnum, TStreamType>
		where TEnum : struct
		where TStreamType : struct
	{
		/// <summary>Integer-type to stream the enum value as</summary>
		static readonly Type kStreamType;
		/// <summary>Enum type to stream</summary>
		static readonly Type kEnumType;
		/// <summary><see cref="kEnumType"/>'s integer type used to represent its raw value</summary>
		static readonly Type kUnderlyingType;
		/// <summary>True when <see cref="kUnderlyingType"/> != <see cref="kStreamType"/></summary>
		static readonly bool kUnderlyingTypeNeedsConversion;

		/// <summary>Auto-generated method for reading enum values</summary>
		static readonly ReadDelegate kRead;
		/// <summary>Auto-generated method for writing enum values</summary>
		static readonly Action<BinaryWriter, TEnum> kWrite;

		/// <summary>Object for referencing the streamer functionality as an instance instead of as a type</summary>
		public static readonly IEnumBinaryStreamer<TEnum, TStreamType> Instance;

		static void AssertStreamTypeIsValid()
		{
			var tc = Type.GetTypeCode(kStreamType);

			if (!EnumUtils.TypeIsSupported(tc))
			{
				var message = string.Format("{0} is an invalid stream type", kStreamType);

				throw new NotSupportedException(message);
			}
		}

		/// <summary>Initializes the <see cref="EnumBinaryStreamer{TEnum}"/> class by generating the IO methods.</summary>
		static EnumBinaryStreamer()
		{
			kEnumType = typeof(TEnum);
			kStreamType = typeof(TStreamType);
			kUnderlyingType = Enum.GetUnderlyingType(kEnumType);

			EnumUtils.AssertTypeIsEnum(kEnumType);
			EnumUtils.AssertUnderlyingTypeIsSupported(kEnumType, kUnderlyingType);
			AssertStreamTypeIsValid();

			kUnderlyingTypeNeedsConversion = kUnderlyingType != kStreamType;

			kRead = GenerateReadMethod();
			kWrite = GenerateWriteMethod();

			Instance = new EnumBinaryStreamer<TEnum, TStreamType>();
		}

		#region Method generators
		/// <summary>Signature for a method which reads a <typeparamref name="TEnum"/> value from a stream</summary>
		/// <param name="s">Reader we're streaming from</param>
		/// <param name="v">Value read from the stream</param>
		public delegate void ReadDelegate(BinaryReader s, out TEnum v);

		/// <summary>Generates a method similar to this:
		/// <code>
		/// void Read(BinaryReader s, out TEnum v)
		/// {
		///     v = (kUnderlyingType)s.Read[TStreamType]();
		/// }
		/// </code>
		/// </summary>
		/// <returns>The generated method.</returns>
		/// <remarks>
		/// If <see cref="kUnderlyingType"/> is the same as <typeparamref name="TStreamType"/>, no conversion code is generated
		/// </remarks>
		static ReadDelegate GenerateReadMethod()
		{
			// Get a "ref type" of the enum we're dealing with so we can define the enum value as an 'out' parameter
			var enum_ref = kEnumType.MakeByRefType();

			//////////////////////////////////////////////////////////////////////////
			// Define the generated method's parameters
			var param_s =		Expr.Parameter(kBinaryReaderType, "s");					// BinaryReader s
			var param_v =		Expr.Parameter(enum_ref, "v");							// ref TEnum v

			//////////////////////////////////////////////////////////////////////////
			// Define the Read call
			var call_read =		Expr.Call(param_s, StreamType<TStreamType>.kRead);		// i.e., 's.Read<Type>()'
			var read_result =	kUnderlyingTypeNeedsConversion ?						// If the underlying type is different from the type we're reading, 
									Expr.Convert(call_read, kUnderlyingType) :			// we need to cast the Read result from TStreamType to kUnderlyingType
									(Expr)call_read;

			//////////////////////////////////////////////////////////////////////////
			// Define the member assignment
			var param_v_member =Expr.PropertyOrField(param_v, EnumUtils.kMemberName);	// i.e., 'v.value__'
			// i.e., 'v.value__ = s.Read<Type>()' or 'v.value__ = (kUnderlyingType)s.Read<Type>()'
			var assign =		Expr.Assign(param_v_member, read_result);

			//////////////////////////////////////////////////////////////////////////
			// Generate a method based on the expression tree we've built
			var lambda =		Expr.Lambda<ReadDelegate>(assign, param_s, param_v);
			return lambda.Compile();
		}

		/// <summary>Generates a method similar to this:
		/// <code>
		/// void Write(BinaryWriter s, TEnum v)
		/// {
		///     s.Write((TStreamType)v);
		/// }
		/// </code>
		/// </summary>
		/// <returns>The generated method.</returns>
		/// <remarks>
		/// If <see cref="kUnderlyingType"/> is the same as <typeparamref name="TStreamType"/>, no conversion code is generated
		/// </remarks>
		static Action<System.IO.BinaryWriter, TEnum> GenerateWriteMethod()
		{
			//////////////////////////////////////////////////////////////////////////
			// Define the generated method's parameters
			var param_s =		Expr.Parameter(kBinaryWriterType, "s");					// BinaryWriter s
			var param_v =		Expr.Parameter(kEnumType, "v");							// TEnum v

			//////////////////////////////////////////////////////////////////////////
			// Define the member access
			var param_v_member =Expr.PropertyOrField(param_v, EnumUtils.kMemberName);	// i.e., 'v.value__'
			var write_param =	kUnderlyingTypeNeedsConversion ?						// If the underlying type is different from the type we're writing, 
									Expr.Convert(param_v_member, kStreamType) :			// we need to cast the Write param from kUnderlyingType to TStreamType
									(Expr)param_v_member;

			//////////////////////////////////////////////////////////////////////////
			// Define the Write call
			// i.e., 's.Write(v.value__)' or 's.Write((TStreamType)v.value__)'
			var call_write =	Expr.Call(param_s, StreamType<TStreamType>.kWrite, write_param);

			//////////////////////////////////////////////////////////////////////////
			// Generate a method based on the expression tree we've built
			var lambda = Expr.Lambda<Action<BinaryWriter, TEnum>>(call_write, param_s, param_v);
			return lambda.Compile();
		}
		#endregion

		#region Static interface
		/// <summary>Stream a <typeparamref name="TEnum"/> value from a <see cref="BinaryReader"/></summary>
		/// <param name="s">Reader we're streaming from</param>
		/// <returns>Value read from the stream</returns>
		public static TEnum Read(BinaryReader s)
		{
			TEnum value;
			kRead(s, out value);

			return value;
		}
		/// <summary>Stream a <typeparamref name="TEnum"/> value from a <see cref="BinaryReader"/></summary>
		/// <param name="s">Reader we're streaming from</param>
		/// <param name="value">Value read from the stream</param>
		public static void Read(BinaryReader s, out TEnum value)	{ kRead(s, out value); }
		/// <summary>Stream a <typeparamref name="TEnum"/> value to a <see cref="BinaryWriter"/></summary>
		/// <param name="s">Writer we're streaming to</param>
		/// <param name="value"></param>
		public static void Write(BinaryWriter s, TEnum value)		{ kWrite(s, value); }
		#endregion

		#region IEnumBinaryStreamer<TEnum,TStreamType> Members
		TEnum IEnumBinaryStreamer<TEnum, TStreamType>.Read(BinaryReader s)					{ return Read(s); }
		void IEnumBinaryStreamer<TEnum, TStreamType>.Read(BinaryReader s, out TEnum value)	{ Read(s, out value); }
		void IEnumBinaryStreamer<TEnum, TStreamType>.Write(BinaryWriter s, TEnum value)		{ Write(s, value); }
		#endregion
	};
}