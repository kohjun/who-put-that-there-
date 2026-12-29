using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class SteamPartyTests
    {
        private sealed class FakeLobby : ISteamLobby
        {
            public bool OverlayEnabled { get; set; } = true;
            internal Action<ulong> Created, Joined;
            internal ulong Requested;
            internal int Opens, Reads;
            internal readonly List<ulong> Left = new List<ulong>();
            internal string Code;
            public void CreatePrivate(Action<ulong> done) => Created = done;
            public void Join(ulong lobby, Action<ulong> done) { Requested = lobby; Joined = done; }
            public void SetMemberCode(ulong lobby, string code) => Code = code;
            public string OwnerCode(ulong lobby) { ++Reads; return Code; }
            public void ShowFriends(ulong lobby) => ++Opens;
            public void Leave(ulong lobby) => Left.Add(lobby);
        }

        private FakeLobby api;
        private SteamParty party;
        private RoomSession room;

        [SetUp]
        public void SetUp()
        {
            api = new FakeLobby();
            party = new SteamParty(api);
            room = new RoomSession();
        }

        [TearDown]
        public void TearDown()
        {
            party.Dispose();
            room.Dispose();
        }

        private void Host() => room.OpenOnline(LoopbackTransport.Listen(0), true, "TEST123", "방장", 0);

        [Test]
        public void LaunchOnlyAcceptsOneNumericLobbyAndNeverTreatsItAsARelayCode()
        {
            Assert.That(SteamParty.TryLaunch(new[] { "game.exe", "+connect_lobby", "123456789012345678" },
                out var id), Is.True);
            Assert.That(id, Is.EqualTo(123456789012345678UL));
            foreach (string token in new[] { "", "0", "-1", "+3", "1a2", " 23", "18446744073709551616" })
            {
                Assert.That(SteamParty.TryLaunch(new[] { "+connect_lobby", token }, out id), Is.False);
                Assert.That(id, Is.Zero);
            }
            Assert.That(SteamParty.TryLaunch(new[] { "+connect_lobby", "4", "+connect_lobby", "2" }, out _), Is.False);
            Assert.That(SteamParty.TryLaunch(new[] { "+connect_lobby" }, out _), Is.False);
            Assert.That(SteamParty.TryLaunch(new[] { "+connect", "TEST" }, out _), Is.False);
        }

        [Test]
        public void RejectsExampleAndInvalidAppIds()
        {
            foreach (string bad in new[] { null, "", "0", "+3", "00480", "0123", "12 34", "test", "480", "4294967295", "4294967296" })
                Assert.That(SteamParty.TryAppId(bad, out _), Is.False);
            Assert.That(SteamParty.TryAppId("1234567\n", out var id), Is.True);
            Assert.That(id, Is.EqualTo(1234567));
        }

        [Test]
        public void HostCanReopenFriendsAndLeavingClosesExactlyOnce()
        {
            Host();
            party.Invite(room, 1);
            Assert.That(party.Busy, Is.True);
            Assert.That(api.Code, Is.Null);
            api.Created(17);
            Assert.That(api.Code, Is.EqualTo(room.JoinCode));
            party.Invite(room, 2);
            Assert.That(api.Opens, Is.EqualTo(2));
            room.Leave();
            party.Poll(room, 3);
            party.Dispose();
            CollectionAssert.AreEqual(new ulong[] { 17 }, api.Left);
        }

        [Test]
        public void NoSteamLobbyForSoloLocalOrDisabledOverlay()
        {
            party.Invite(null, 0);
            party.Invite(room, 0);
            room.Host("방장", 0, 0);
            party.Invite(room, 1);
            room.Leave();
            Host();
            api.OverlayEnabled = false;
            party.Invite(room, 2);
            Assert.That(api.Created, Is.Null);
            Assert.That(party.Notice, Is.Not.Empty);
            Assert.That(room.State, Is.EqualTo(RoomState.Lobby));
            Assert.That(room.JoinCode, Is.EqualTo("TEST123"));
            party.Poll(room, 8);
            Assert.That(party.Notice, Is.Null);
        }

        [Test]
        public void LateHostReplyCannotShareTheNextRoomsCode()
        {
            Host();
            party.Invite(room, 0);
            room.Leave();
            room.OpenOnline(LoopbackTransport.Listen(0), true, "DIFFERENT", "방장", 0);
            api.Created(17);
            Assert.That(api.Opens, Is.Zero);
            Assert.That(api.Code, Is.Null);
            CollectionAssert.AreEqual(new ulong[] { 17 }, api.Left);
        }

        [Test]
        public void ReadRequiresButtonAndOnlyReturnsOneValidatedCodeWithoutConnecting()
        {
            party.Offer(19, 0);
            Assert.That(party.Poll(null, 1), Is.Null);
            Assert.That(party.Poll(room, 2), Is.Null);
            Assert.That(api.Requested, Is.Zero);
            party.ReadInvite(room, 3);
            Assert.That(api.Requested, Is.EqualTo(19));
            api.Joined(19);
            api.Code = "invalid:code";
            Assert.That(party.Poll(room, 4), Is.Null);
            api.Code = " abc001 ";
            Assert.That(party.Poll(room, 4.1), Is.Null);
            Assert.That(api.Reads, Is.EqualTo(1));
            Assert.That(party.Poll(room, 4.26), Is.EqualTo("ABC001"));
            Assert.That(party.Poll(room, 5), Is.Null);
            Assert.That(party.Offered || party.Busy || room.Busy || room.IsOnline, Is.False);
            Assert.That(room.State, Is.EqualTo(RoomState.Menu));
            CollectionAssert.AreEqual(new ulong[] { 19 }, api.Left);
        }

        [Test]
        public void LateRepliesAfterTimeoutDoNotOverwriteAnotherInvitation()
        {
            party.Offer(33, 0);
            party.ReadInvite(room, 0);
            var stale = api.Joined;
            party.Poll(room, 12);
            Assert.That(party.Busy, Is.False);
            party.Offer(44, 13);
            party.ReadInvite(room, 13);
            stale(33);
            Assert.That(party.Busy, Is.True);
            api.Joined(44);
            api.Code = "newcode";
            Assert.That(party.Poll(room, 14), Is.EqualTo("NEWCODE"));
            CollectionAssert.AreEqual(new ulong[] { 33, 44 }, api.Left);
        }

        [Test]
        public void ClosedMenuAndMissingMetadataReleaseMembership()
        {
            party.Offer(7, 0);
            party.ReadInvite(room, 1);
            api.Joined(7);
            Assert.That(party.Poll(null, 2), Is.Null);
            party.Offer(8, 3);
            party.ReadInvite(room, 3);
            api.Joined(8);
            Assert.That(party.Poll(room, 15), Is.Null);
            CollectionAssert.AreEqual(new ulong[] { 7, 8 }, api.Left);
            Assert.That(party.Busy, Is.False);
        }

        [Test]
        public void UnrelatedOrExpiredInvitationCannotJoin()
        {
            party.Offer(2, 0);
            party.ReadInvite(room, 120);
            Assert.That(api.Requested, Is.Zero);
            party.Offer(2, 121);
            party.ReadInvite(room, 121);
            api.Joined(999);
            Assert.That(party.Busy, Is.False);
            CollectionAssert.AreEqual(new ulong[] { 999 }, api.Left);
            Assert.That(api.Reads, Is.Zero);
            Assert.That(room.State, Is.EqualTo(RoomState.Menu));
        }

        [Test]
        public void DisposedPartyDropsOutstandingRequests()
        {
            Host();
            party.Invite(room, 0);
            party.Dispose();
            api.Created(5);
            party.Offer(6, 1);
            Assert.That(api.Code, Is.Null);
            Assert.That(party.Offered || party.Busy, Is.False);
            CollectionAssert.AreEqual(new ulong[] { 5 }, api.Left);
        }
    }
}
