using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

using FluentAssertions;

using IKVM.ByteCode.Tests.Decoding;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace IKVM.ByteCode.Tests
{

    [TestClass]
    public class ReadmeTests
    {

        /// <summary>
        /// A name can be left behind when a type or member is renamed or removed, since nothing compiles it.
        /// </summary>
        [TestMethod]
        public void ShouldOnlyNameTypesAndMembersThatExist()
        {
            // single names only, and not those of files, packages or keywords
            var text = File.ReadAllText(ClassFileReader.GetPath("README.md"));
            var names = Regex.Matches(text, "`([A-Z][A-Za-z0-9]*)`").Cast<Match>().Select(i => i.Groups[1].Value).Distinct().ToList();
            names.Should().Contain(nameof(IKVM.ByteCode.Decoding.ClassFile));

            var types = typeof(ByteCodeException).Assembly.GetExportedTypes();
            names.Except(types.Select(i => i.Name)).Except(types.SelectMany(i => i.GetMembers()).Select(i => i.Name)).Should().BeEquivalentTo(nameof(IDisposable));
        }

    }

}
