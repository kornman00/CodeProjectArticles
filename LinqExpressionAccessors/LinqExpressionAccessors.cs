using System;
using Contract = System.Diagnostics.Contracts.Contract;
using Expr = System.Linq.Expressions.Expression;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KSoft
{
	public static partial class Util
	{
		/// <summary>Generate a specific member getter for a specific type</summary>
		/// <typeparam name="T">The type which contains the member</typeparam>
		/// <typeparam name="R">The member's actual type</typeparam>
		/// <param name="field_name">The member's name as defined in <typeparamref name="T"/></param>
		/// <returns>A compiled lambda which can access (get) the member</returns>
		public static Func<T, R> GenerateMemberGetter<T, R>(string member_name)
		{
			Contract.Requires<ArgumentException>(!string.IsNullOrEmpty(member_name));
			Contract.Ensures(Contract.Result<Func<T, R>>() != null);

			var param =		Expr.Parameter(typeof(T), "this");
			var member =	Expr.PropertyOrField(param, member_name);	// basically 'this.member_name'
			var lambda =	Expr.Lambda<Func<T, R>>(member, param);

			return lambda.Compile();
		}

		/// <summary>Generate a specific member getter for a specific type</summary>
		/// <typeparam name="R">The member's actual type</typeparam>
		/// <param name="type">The type which contains the member</param>
		/// <param name="member_name">The member's name as defined in <paramref name="type"/></param>
		/// <returns>A compiled lambda which can access (get) the member</returns>
		public static Func<object, R> GenerateMemberGetter<R>(Type type, string member_name)
		{
			Contract.Requires<ArgumentNullException>(type != null);
			Contract.Requires<ArgumentException>(!string.IsNullOrEmpty(member_name));
			Contract.Ensures(Contract.Result<Func<object, R>>() != null);

			var param =		Expr.Parameter(typeof(object), "this");
			var cast_param =Expr.Convert(param, type);						// '((type)this)'
			var member =	Expr.PropertyOrField(cast_param, member_name);	// basically 'this.member_name'
			var lambda =	Expr.Lambda<Func<object, R>>(member, param);

			return lambda.Compile();
		}

		/// <summary>Signature for a method which sets a specific member of a value type</summary>
		/// <typeparam name="T">Type of the value-type we're fondling</typeparam>
		/// <typeparam name="V">Type of the value we're setting</typeparam>
		/// <param name="this">The object instance to fondle</param>
		/// <param name="value">The new value to set the member to</param>
		public delegate void ValueTypeMemberSetterDelegate<T, V>(ref T @this, V value);
		/// <summary>Signature for a method which sets a specific member of a reference type</summary>
		/// <typeparam name="T">Type of the reference-type we're fondling</typeparam>
		/// <typeparam name="V">Type of the value we're setting</typeparam>
		/// <param name="this">The object instance to fondle</param>
		/// <param name="value">The new value to set the member to</param>
		public delegate void ReferenceTypeMemberSetterDelegate<T, V>(T @this, V value);

		/// <summary>Generate a specific member setter for a specific value type</summary>
		/// <typeparam name="T">The type which contains the member</typeparam>
		/// <typeparam name="V">The member's actual type</typeparam>
		/// <param name="member_name">The member's name as defined in <typeparamref name="T"/></param>
		/// <returns>A compiled lambda which can access (set) the member</returns>
		public static ValueTypeMemberSetterDelegate<T, V> GenerateValueTypeMemberSetter<T, V>(string member_name)
			where T : struct
		{
			Contract.Requires<ArgumentException>(!string.IsNullOrEmpty(member_name));
			Contract.Ensures(Contract.Result<ValueTypeMemberSetterDelegate<T, V>>() != null);

			// Get a "ref type" of the value-type we're dealing with
			// Eg: Guid => "System.Guid&"
			var this_ref = typeof(T).MakeByRefType();

			var param_this =	Expr.Parameter(this_ref, "this");
			var param_value =	Expr.Parameter(typeof(V), "value");				// the member's new value
			var member =		Expr.PropertyOrField(param_this, member_name);	// i.e., 'this.member_name'
			var assign =		Expr.Assign(member, param_value);				// i.e., 'this.member_name = value'
			var lambda =		Expr.Lambda<ValueTypeMemberSetterDelegate<T, V>>(assign, param_this, param_value);

			return lambda.Compile();
		}

		/// <summary>Generate a specific member setter for a specific reference type</summary>
		/// <typeparam name="T">The type which contains the member</typeparam>
		/// <typeparam name="V">The member's actual type</typeparam>
		/// <param name="member_name">The member's name as defined in <typeparamref name="T"/></param>
		/// <returns>A compiled lambda which can access (set) the member</returns>
		public static ReferenceTypeMemberSetterDelegate<T, V> GenerateReferenceTypeMemberSetter<T, V>(string member_name)
			where T : class
		{
			Contract.Requires<ArgumentException>(!string.IsNullOrEmpty(member_name));
			Contract.Ensures(Contract.Result<ReferenceTypeMemberSetterDelegate<T, V>>() != null);

			var param_this =	Expr.Parameter(typeof(T), "this");
			var param_value =	Expr.Parameter(typeof(V), "value");				// the member's new value
			var member =		Expr.PropertyOrField(param_this, member_name);	// i.e., 'this.member_name'
			var assign =		Expr.Assign(member, param_value);				// i.e., 'this.member_name = value'
			var lambda =		Expr.Lambda<ReferenceTypeMemberSetterDelegate<T, V>>(assign, param_this, param_value);

			return lambda.Compile();
		}
		/// <summary>Generate a specific member setter for a specific reference type</summary>
		/// <typeparam name="V">The member's actual type</typeparam>
		/// <param name="type">The type which contains the member</param>
		/// <param name="member_name">The member's name as defined in <paramref name="type"/></param>
		/// <returns>A compiled lambda which can access (set) the member</returns>
		public static ReferenceTypeMemberSetterDelegate<object, V> GenerateReferenceTypeMemberSetter<V>(Type type, string member_name)
		{
			Contract.Requires<ArgumentNullException>(type != null);
			Contract.Requires<ArgumentException>(!string.IsNullOrEmpty(member_name));
			Contract.Requires<ArgumentException>(!type.IsValueType, "Type must be a reference type");
			Contract.Ensures(Contract.Result<ReferenceTypeMemberSetterDelegate<object, V>>() != null);

			var param_this =	Expr.Parameter(typeof(object), "this");
			var param_value =	Expr.Parameter(typeof(V), "value");				// the member's new value
			var cast_this =		Expr.Convert(param_this, type);					// i.e., '((type)this)'
			var member =		Expr.PropertyOrField(cast_this, member_name);	// i.e., 'this.member_name'
			var assign =		Expr.Assign(member, param_value);				// i.e., 'this.member_name = value'
			var lambda =		Expr.Lambda<ReferenceTypeMemberSetterDelegate<object, V>>(assign, param_this, param_value);

			return lambda.Compile();
		}
	};

	namespace Test
	{
		[TestClass]
		public class UtilTest
		{
			/// <summary>
			///Gets or sets the test context which provides
			///information about and functionality for the current test run.
			///</summary>
			public TestContext TestContext { get; set; }

			static readonly byte[] kSrcData = new byte[] { // "FD6FF4D2-70F4-4333-BFA3-1EBC0866368F"
				0xD2, 0xF4, 0x6F, 0xFD,	//0xFD6FF4D2, 
				0xF4, 0x70,				//0x70F4, 
				0x33, 0x43,				//0x4333, 
				0xBF, 0xA3, 0x1E, 0xBC, 0x08, 0x66, 0x36, 0x8F
			};
			static readonly Guid kSrcValue = new Guid(kSrcData);

			// After modifications, D2 should now be D3
			static readonly byte[] kTargetData = new byte[] { // "FD6FF4D3-70F4-4333-BFA3-1EBC0866368F"
				0xD3, 0xF4, 0x6F, 0xFD,	//0xFD6FF4D3, 
				0xF4, 0x70,				//0x70F4, 
				0x33, 0x43,				//0x4333, 
				0xBF, 0xA3, 0x1E, 0xBC, 0x08, 0x66, 0x36, 0x8F
			};
			static readonly Guid kTargetValue = new Guid(kTargetData);

			[TestMethod]
			public void GenerateMemberAccessorsTest()
			{
				// Generate accessors for Data1 of Guid (internally defined as "int _a")
				var kGetData1 = Util.GenerateMemberGetter<Guid, int>("_a");
				var kSetData1 = Util.GenerateValueTypeMemberSetter<Guid, int>("_a");

				Guid test_value = kSrcValue;

				// Increment the Data1 part of the Guid by one
				int new_data1 = kGetData1(test_value) + 1;
				// Update test_value with the new Data1 value
				kSetData1(ref test_value, new_data1);

				Console.WriteLine("before member access:\t{0}", kSrcValue.ToString().ToUpper());
				// before member access:	FD6FF4D2-70F4-4333-BFA3-1EBC0866368F
				// this char will change           ^
				Console.WriteLine("after member access:\t{0}", test_value.ToString().ToUpper());
				// after member access:		FD6FF4D3-70F4-4333-BFA3-1EBC0866368F
				// this char changed               ^

				// After our member setter, test_value should compare exactly to kTargetValue
				Assert.IsTrue( kTargetValue.CompareTo(test_value) == 0 );
			}
		};
	};
}