using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KSoft.Test
{
	using TypeCodeStreamer8 = EnumBinaryStreamer<System.TypeCode, byte>;
	using TypeCodeStreamer32 = EnumBinaryStreamer<System.TypeCode, int>;
	using TypeCodeStreamer64 = EnumBinaryStreamer<System.TypeCode, long>;

	[TestClass]
	public class EnumBinaryStreamerTest
	{
		/// <summary>
		///Gets or sets the test context which provides
		///information about and functionality for the current test run.
		///</summary>
		public TestContext TestContext { get; set; }

		/// <summary>Test with conditions that don't require a conversion</summary>
		[TestMethod]
		public void EnumBinaryStreamer_Test()
		{
			using (var ms = new System.IO.MemoryStream())
			using (var br = new BinaryReader(ms))
			using (var bw = new BinaryWriter(ms))
			{
				const System.TypeCode kExpectedValue = System.TypeCode.String;
				var value = kExpectedValue;

				TypeCodeStreamer32.Write(bw, value);
				ms.Position = 0;
				TypeCodeStreamer32.Read(br, out value);

				Assert.IsTrue(value == kExpectedValue);

				//////////////////////////////////////////////////////////////////////////
				// Test the instance interface
				var streamer_instance = TypeCodeStreamer32.Instance;
				ms.Position = 0;

				streamer_instance.Write(bw, value);
				ms.Position = 0;
				streamer_instance.Read(br, out value);

				Assert.IsTrue(value == kExpectedValue);
			}
		}

		/// <summary>Test with conditions that require a down-cast conversion</summary>
		[TestMethod]
		public void EnumBinaryStreamer_TestWithDownCast()
		{
			using (var ms = new System.IO.MemoryStream())
			using (var br = new BinaryReader(ms))
			using (var bw = new BinaryWriter(ms))
			{
				const System.TypeCode kExpectedValue = System.TypeCode.String;
				var value = kExpectedValue;

				TypeCodeStreamer8.Write(bw, value);
				ms.Position = 0;
				TypeCodeStreamer8.Read(br, out value);

				Assert.IsTrue(value == kExpectedValue);

				//////////////////////////////////////////////////////////////////////////
				// Test the instance interface
				var streamer_instance = TypeCodeStreamer8.Instance;
				ms.Position = 0;

				streamer_instance.Write(bw, value);
				ms.Position = 0;
				streamer_instance.Read(br, out value);

				Assert.IsTrue(value == kExpectedValue);
			}
		}

		/// <summary>Test with conditions that require an up-cast conversion</summary>
		[TestMethod]
		public void EnumBinaryStreamer_TestWithUpCast()
		{
			using (var ms = new System.IO.MemoryStream())
			using (var br = new BinaryReader(ms))
			using (var bw = new BinaryWriter(ms))
			{
				const System.TypeCode kExpectedValue = System.TypeCode.String;
				var value = kExpectedValue;

				TypeCodeStreamer64.Write(bw, value);
				ms.Position = 0;
				TypeCodeStreamer64.Read(br, out value);

				Assert.IsTrue(value == kExpectedValue);

				//////////////////////////////////////////////////////////////////////////
				// Test the instance interface
				var streamer_instance = TypeCodeStreamer64.Instance;
				ms.Position = 0;

				streamer_instance.Write(bw, value);
				ms.Position = 0;
				streamer_instance.Read(br, out value);

				Assert.IsTrue(value == kExpectedValue);
			}
		}
	};
}