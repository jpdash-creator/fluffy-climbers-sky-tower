using System;

namespace FluffyClimbers.Leaderboard
{
    /// <summary>
    /// GENERIC CORE: one HTTP call with a bearer token and ONE token refresh. Hooks: <see cref="ILeaderboardAuth"/> (where the token comes from) and <see cref="ILeaderboardTransport"/> (how the call is sent).
    /// No token gives a reply with NoToken set and nothing is sent; a 401 fetches one fresh token and repeats the call once; any other reply, or a network error, is passed on as it is. done runs exactly once,
    /// on the thread the transport answers on. Used by the leaderboard client and the save backup client, so both treat tokens the same way.
    /// </summary>
    public static class AuthorizedCall
    {
        public static void Send(ILeaderboardAuth auth, ILeaderboardTransport net, string method, string url, string body, Action<HttpReply> done)
        {
            auth.GetIdToken(false, token =>
            {
                if (string.IsNullOrEmpty(token)) { done(new HttpReply { NoToken = true }); return; }
                net.Send(method, url, token, body, r =>
                {
                    if (r.NetworkError || r.Status != 401) { done(r); return; }
                    auth.GetIdToken(true, fresh =>
                    {
                        if (string.IsNullOrEmpty(fresh)) { done(r); return; }
                        net.Send(method, url, fresh, body, done);
                    });
                });
            });
        }
    }
}
