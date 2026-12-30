using System;
using System.Collections.Generic;
using System.Text;

namespace Rappd.Data.Sample.Abstractions
{
    internal interface IBaseReference
    {
        public string Type { get; }
        public int Test { get; }
    }
    [BaseInterface(nameof(Type))]
    internal interface IBase : IBaseReference
    {
        public string Id { get; }
    }
    [SubInterface<IBase>(TYPE)]
    internal interface ISub : IBase
    {
        public const string TYPE = "sub";

        public string Name { get; init; }
    }
    [SubInterface<IBase>(TYPE)]
    internal interface ISubZ : IBase
    {
        public const string TYPE = "sub2";

        public string NameZ { get; init; }
    }
}
