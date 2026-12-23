using System.Text.Json;
using BookApplication.Models;
using BookApplication.Repositories;
using BookApplication.Services;
using NSubstitute;
using Xunit;

namespace BookApplication.Tests;

public class ReservationServiceCancelTests
{
    private readonly IReservationRepository _reservations = Substitute.For<IReservationRepository>();
    private readonly IReservationQueueService _queue = Substitute.For<IReservationQueueService>();
    private readonly ReservationService _service;

    public ReservationServiceCancelTests()
    {
        _service = new ReservationService(_reservations, Substitute.For<IBookRepository>(),
            Substitute.For<ILoanRepository>(), _queue);
    }

    [Fact]
    public async Task CancelAsync_UnknownReservation_ReturnsNotFound()
    {
        var id = Guid.NewGuid();
        _reservations.GetByIdAsync(id).Returns((Reservation?)null);

        var (body, status) = await _service.CancelAsync(Guid.NewGuid(), false, id);

        Assert.Equal(404, status);
        Assert.Equal("not_found", ErrorCode(body));
    }

    [Fact]
    public async Task CancelAsync_OtherReader_ReturnsForbidden()
    {
        var reservation = CreateReservation(ReservationStatus.WAITING);

        var (body, status) = await _service.CancelAsync(Guid.NewGuid(), false, reservation.Id);

        Assert.Equal(403, status);
        Assert.Equal("forbidden", ErrorCode(body));
        Assert.Equal(ReservationStatus.WAITING, reservation.Status);
    }

    [Theory]
    [InlineData(ReservationStatus.FULFILLED, "already_fulfilled")]
    [InlineData(ReservationStatus.CANCELLED, "not_active")]
    [InlineData(ReservationStatus.EXPIRED, "not_active")]
    public async Task CancelAsync_ClosedReservation_ReturnsConflict(
        ReservationStatus initialStatus, string expectedError)
    {
        var reservation = CreateReservation(initialStatus);

        var (body, status) = await _service.CancelAsync(reservation.UserId, false, reservation.Id);

        Assert.Equal(409, status);
        Assert.Equal(expectedError, ErrorCode(body));
        Assert.Equal(initialStatus, reservation.Status);
    }

    [Fact]
    public async Task CancelAsync_WaitingReservation_SavesCancellation()
    {
        var reservation = CreateReservation(ReservationStatus.WAITING);

        var (body, status) = await _service.CancelAsync(reservation.UserId, false, reservation.Id);

        Assert.Equal(200, status);
        Assert.Equal(ReservationStatus.CANCELLED, reservation.Status);
        _reservations.Received(1).Update(reservation);
        await _reservations.Received(1).SaveChangesAsync();
    }

    [Fact]
    public async Task CancelAsync_ReadyReservation_AdvancesQueueForReservedBook()
    {
        var reservation = CreateReservation(ReservationStatus.READY);

        var (_, status) = await _service.CancelAsync(reservation.UserId, false, reservation.Id);

        Assert.Equal(200, status);
        Assert.Equal(ReservationStatus.CANCELLED, reservation.Status);
        _reservations.Received(1).Update(reservation);
        await _queue.Received(1).AdvanceQueueForBookAsync(reservation.BookId);
        await _reservations.Received(1).SaveChangesAsync();
    }

    [Fact]
    public async Task CancelAsync_Librarian_CanCancelAnotherReadersReservation()
    {
        var reservation = CreateReservation(ReservationStatus.WAITING);
        var librarianId = Guid.NewGuid();

        var (_, status) = await _service.CancelAsync(librarianId, true, reservation.Id);

        Assert.Equal(200, status);
        Assert.Equal(ReservationStatus.CANCELLED, reservation.Status);
        await _reservations.Received(1).SaveChangesAsync();
    }

    [Fact]
    public async Task CancelAsync_OtherReadersFulfilledReservation_ReturnsForbiddenInsteadOfConflict()
    {
        var reservation = CreateReservation(ReservationStatus.FULFILLED);

        var (body, status) = await _service.CancelAsync(Guid.NewGuid(), false, reservation.Id);

        Assert.Equal(403, status);
        Assert.Equal("forbidden", ErrorCode(body));
        Assert.Equal(ReservationStatus.FULFILLED, reservation.Status);
    }

    [Fact]
    public async Task CancelAsync_ReadyReservationCancelledTwice_AdvancesQueueOnlyOnce()
    {
        var reservation = CreateReservation(ReservationStatus.READY);

        var first = await _service.CancelAsync(reservation.UserId, false, reservation.Id);
        var second = await _service.CancelAsync(reservation.UserId, false, reservation.Id);

        Assert.Equal(200, first.status);
        Assert.Equal(409, second.status);
        Assert.Equal("not_active", ErrorCode(second.body));
        Assert.Equal(ReservationStatus.CANCELLED, reservation.Status);
        _reservations.Received(1).Update(reservation);
        await _queue.Received(1).AdvanceQueueForBookAsync(reservation.BookId);
        await _reservations.Received(1).SaveChangesAsync();
    }

    private Reservation CreateReservation(ReservationStatus status)
    {
        var reservation = new Reservation
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            BookId = Guid.NewGuid(),
            Status = status
        };
        _reservations.GetByIdAsync(reservation.Id).Returns(reservation);
        return reservation;
    }

    private static string? ErrorCode(object? body) =>
        JsonSerializer.SerializeToElement(body).GetProperty("error").GetString();
}
