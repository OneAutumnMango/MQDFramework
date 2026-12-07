using System.Collections.Generic;
using MQDFramework.Modding;

namespace MQDFramework.Tests.Helpers
{
    public sealed class FakePatchContextFactory : IPatchContextFactory
    {
        public int CreateCount { get; private set; }

        public List<string> Ids { get; } = new List<string>();

        public IPatchContext Create(string id)
        {
            CreateCount++;
            Ids.Add(id);
            return new FakePatchContext(id);
        }

        private sealed class FakePatchContext : IPatchContext
        {
            public FakePatchContext(string id)
            {
                Id = id;
            }

            public string Id { get; }
        }
    }
}
