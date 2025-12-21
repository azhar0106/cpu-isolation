namespace CpuIsolation.Core.Tests;

public class ReservationTests
{
    [Theory]
    [InlineData(6, null, null)]
    [InlineData(6, new int[] { 1, 2, 3, 4, 5 }, "3e-00-00-00-00-00-00-00")]
    [InlineData(12, new int[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 }, "fe-0f-00-00-00-00-00-00")]
    public void TestReservation(int cpuCount, int[]? cpusToReserve, string? expectedHex)
    {
        var mockStore = new MockReservedCpuSetsStore();
        var helper = new ReservedCpuSetsHelper(cpuCount, mockStore);

        helper.SetReservedCpuSets(cpusToReserve);

        var storedBytes = mockStore.GetReservedCpuSets();
        var hex = storedBytes is null ? null : BitConverter.ToString(storedBytes).ToLower();
        Assert.Equal(expectedHex, hex);

        // test retrieval
        var retrievedCpus = helper.GetReservedCpuSets();
        Assert.Equal(cpusToReserve?.OrderBy(c => c), retrievedCpus?.OrderBy(c => c));
    }
}