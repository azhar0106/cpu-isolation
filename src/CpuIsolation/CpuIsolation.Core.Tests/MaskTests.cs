namespace CpuIsolation.Core.Tests;

public class MaskTests
{
    [Theory]
    [InlineData(0b__0000_0000__0000_0000__0000_0000__0000_0000, "00-00-00-00")] // 0
    [InlineData(0b__0000_0000__0000_0000__0000_0000__0000_0001, "01-00-00-00")] // 2^0 = 1
    [InlineData(0b__0000_0000__0000_0000__0000_0000__0001_0000, "10-00-00-00")] // 2^4 = 16
    [InlineData(0b__0000_0000__0000_0000__0000_0001__0000_0000, "00-01-00-00")] // 2^8 = 256
    [InlineData(0b__0000_0000__0000_0000__0001_0000__0000_0000, "00-10-00-00")] // 2^12 = 4096
    [InlineData(0b__0000_0000__0000_0001__0000_0000__0000_0000, "00-00-01-00")] // 2^16 = 65536
    [InlineData(0b__0000_0000__0001_0000__0000_0000__0000_0000, "00-00-10-00")] // 2^20 = 1048576
    [InlineData(0b__0000_0001__0000_0000__0000_0000__0000_0000, "00-00-00-01")] // 2^24 = 16777216
    [InlineData(0b__0001_0000__0000_0000__0000_0000__0000_0000, "00-00-00-10")] // 2^28 = 268435456
    public void BinaryToHex(uint number, string hex)
    {
        /*
         * This test demonstrates little endian nature of integer representation in memory.
         */
        var bytes = BitConverter.GetBytes(number);
        var hexString = BitConverter.ToString(bytes);
        Assert.Equal(hex, hexString);
    }

    [Theory]
    [InlineData("c0-00-00-00", 0b__0000_0000__0000_0000__0000_0000__1100_0000)] // Last 2 reserved, 8 CPU system
    [InlineData("0c-00-00-00", 0b__0000_0000__0000_0000__0000_0000__0000_1100)] // Last 2 reserved, 4 CPU system
    [InlineData("3e-00-00-00", 0b__0000_0000__0000_0000__0000_0000__0011_1110)] // Last 5 reserved, 6 CPU system
    [InlineData("e0-00-00-00", 0b__0000_0000__0000_0000__0000_0000__1110_0000)]
    [InlineData("f8-00-00-00", 0b__0000_0000__0000_0000__0000_0000__1111_1000)]
    public void HexToBinary(string hex, uint binary)
    {
        var bytes = hex.Split('-').Select(b => Convert.ToByte(b, 16)).ToArray();
        var number = BitConverter.ToUInt32(bytes, 0);
        Assert.Equal(binary, number);
        
        // check reverse conversion
        var backBytes = BitConverter.GetBytes(number);
        var backHex = BitConverter.ToString(backBytes);
        Assert.Equal(hex.ToUpper(), backHex);
    }
}