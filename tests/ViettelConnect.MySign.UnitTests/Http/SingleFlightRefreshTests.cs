using ViettelConnect.MySign.Application.Abstractions;
using ViettelConnect.MySign.Infrastructure.Http;
using Xunit;

namespace ViettelConnect.MySign.UnitTests.Http;

public class SingleFlightRefreshTests
{
    private static readonly AccessToken Stale = new("stale", DateTimeOffset.UtcNow.AddHours(1));
    private static readonly AccessToken Fresh = new("fresh", DateTimeOffset.UtcNow.AddHours(1));

    // Lượt đã xong nhưng continuation xoá ô chưa kịp chạy (tác vụ hoàn tất bất đồng bộ): lời gọi kế tiếp phải bắt đầu
    // lượt mới, không được nhập lại lượt cũ và nhận lại kết quả cũ (lỗi chập chờn của RefreshOn401Tests trên CI).
    [Fact]
    public async Task A_finished_flight_is_never_joined_even_before_its_slot_is_removed()
    {
        for (var i = 0; i < 200; i++)
        {
            var flights = new SingleFlightRefresh();
            var gate = new TaskCompletionSource<AccessToken>(TaskCreationOptions.RunContinuationsAsynchronously);
            var first = flights.RefreshAsync("k", _ => gate.Task, CancellationToken.None);

            gate.SetResult(Stale);
            var second = await flights.RefreshAsync("k", _ => Task.FromResult(Fresh), CancellationToken.None);

            Assert.Same(Stale, await first);
            Assert.Same(Fresh, second);
        }
    }
}
