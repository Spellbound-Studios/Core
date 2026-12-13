// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Spellbound.Core.Editor.Tests {
    public class DocumentationExamplesTests {
        private const string ReadmePath = "Packages/com.spellboundstudios.core/README.md";
        private const string DocumentationFolder = "Packages/com.spellboundstudios.core/Documentation~";
        private const string IndexPageName = "index.md";
        private const string ExamplesFolder = "Packages/com.spellboundstudios.core/Tests/Editor/DocumentationExamples";
        private const string CodeFence = "```csharp";
        private const string ClosingFence = "```";

        private static readonly string[] MisnamedCodeFences = { "```cs", "```c#" };

        private static readonly Regex Whitespace = new Regex("\\s+", RegexOptions.Compiled);

        private static readonly Regex Link = new Regex("\\[[^\\]]*\\]\\(([^)\\s]+)(\\s+\"[^\"]*\")?\\)",
            RegexOptions.Compiled);

        private static List<string> Documents() {
            var documents = new List<string> { ReadmePath };

            if (Directory.Exists(DocumentationFolder)) {
                documents.AddRange(Directory.GetFiles(DocumentationFolder, "*.md")
                    .Select(path => path.Replace('\\', '/'))
                    .OrderBy(path => path, StringComparer.Ordinal));
            }

            return documents;
        }

        private static string[] Lines(string document) {
            return File.ReadAllText(document).Replace("\r\n", "\n").Split('\n');
        }

        private static List<string> CodeExamples(string document) {
            return CodeExamples(document, Lines(document), new List<string>());
        }

        private static List<string> CodeExamples(string document, string[] lines, List<string> problems) {
            var examples = new List<string>();
            List<string> example = null;
            var opened = 0;

            for (var index = 0; index < lines.Length; index++) {
                var line = lines[index];
                var trimmed = line.Trim();

                if (example == null) {
                    if (trimmed == CodeFence) {
                        example = new List<string>();
                        opened = index + 1;
                    }
                    else if (MisnamedCodeFences.Any(fence => string.Equals(trimmed, fence,
                                 StringComparison.OrdinalIgnoreCase))) {
                        problems.Add(document + ":" + (index + 1) + " opens a code block with " + trimmed
                                     + "; tag it csharp so it is compiled with the examples.");
                    }

                    continue;
                }

                if (trimmed == ClosingFence) {
                    if (example.All(string.IsNullOrWhiteSpace)) {
                        problems.Add(document + ":" + opened + " holds an empty csharp code block.");
                    }
                    else {
                        examples.Add(string.Join("\n", example));
                    }

                    example = null;
                    continue;
                }

                example.Add(line);
            }

            return examples;
        }

        private static List<string> ProseLines(string document) {
            var prose = new List<string>();
            var insideFence = false;

            foreach (var line in Lines(document)) {
                if (line.Trim().StartsWith(ClosingFence, StringComparison.Ordinal)) {
                    insideFence = !insideFence;
                    continue;
                }

                if (!insideFence) {
                    prose.Add(line);
                }
            }

            return prose;
        }

        private static List<string> ExampleSources() {
            var sources = new List<string>();

            if (!Directory.Exists(ExamplesFolder)) {
                return sources;
            }

            foreach (var file in Directory.GetFiles(ExamplesFolder, "*.cs")) {
                sources.Add(Normalised(File.ReadAllText(file)));
            }

            return sources;
        }

        private static string Normalised(string text) {
            return Whitespace.Replace(text, " ").Trim();
        }

        private static bool IsIndexPage(string document) {
            return document.EndsWith("/" + IndexPageName, StringComparison.Ordinal);
        }

        private static bool IsRelative(string target) {
            return !target.StartsWith("#", StringComparison.Ordinal)
                   && !target.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase)
                   && !target.Contains("://");
        }

        private static List<string> CodeBlockProblems(string text) {
            var problems = new List<string>();
            CodeExamples("page.md", text.Replace("\r\n", "\n").Split('\n'), problems);
            return problems;
        }

        [TestCase("```csharp\n```")]
        [TestCase("Text.\n\n```csharp\n\n   \n```\n")]
        public void AnEmptyCsharpCodeBlockIsAProblem(string text) {
            var problems = CodeBlockProblems(text);
            Assert.AreEqual(1, problems.Count, string.Join("\n", problems));
            StringAssert.Contains("holds an empty csharp code block", problems[0]);
        }

        [TestCase("```cs\nvar roll = 4;\n```", "```cs")]
        [TestCase("Text.\n\n```c#\nvar roll = 4;\n```\n", "```c#")]
        [TestCase("```CS\nvar roll = 4;\n```", "```CS")]
        public void ACodeBlockTaggedCsOrCSharpIsAProblemThatAsksForCsharp(string text, string fence) {
            var problems = CodeBlockProblems(text);
            Assert.AreEqual(1, problems.Count, string.Join("\n", problems));
            StringAssert.Contains("opens a code block with " + fence + "; tag it csharp", problems[0]);
        }

        [TestCase("```csharp\nvar roll = 4;\n```")]
        [TestCase("```bash\nunity command spellbound_run --line \"core help\"\n```")]
        [TestCase("```\n\"com.spellboundstudios.core\": \"address\"\n```")]
        public void ACsharpBlockWithCodeOrABlockOfAnotherLanguageIsNoProblem(string text) {
            CollectionAssert.IsEmpty(CodeBlockProblems(text));
        }

        [Test]
        public void EveryCodeExampleInTheReadmeAndThePagesIsCompiledInTheExamplesFolder() {
            var sources = ExampleSources();
            var failures = new List<string>();

            foreach (var document in Documents()) {
                var problems = new List<string>();
                var examples = CodeExamples(document, Lines(document), problems);
                failures.AddRange(problems);

                if (examples.Count == 0 && !IsIndexPage(document)) {
                    failures.Add(document + " holds no csharp code example.");
                    continue;
                }

                var missing = examples.Where(example => !sources.Exists(source => source.Contains(Normalised(example))))
                    .ToList();

                if (missing.Count > 0) {
                    failures.Add(missing.Count + " of the " + examples.Count + " code examples in " + document
                                 + " have no compiled copy under " + ExamplesFolder + ":\n\n"
                                 + string.Join("\n\n", missing));
                }
            }

            Assert.IsEmpty(failures, string.Join("\n\n", failures));
        }

        [Test]
        public void EveryFileInTheExamplesFolderHoldsACodeExampleOfTheReadmeOrAPage() {
            var examples = Documents().SelectMany(CodeExamples).Select(Normalised).ToList();
            var sources = ExampleSources();
            var unused = sources.Count(source => !examples.Exists(source.Contains));

            Assert.IsNotEmpty(sources, ExamplesFolder + " holds no example source.");
            Assert.AreEqual(0, unused, unused + " files under " + ExamplesFolder
                                       + " hold no code example of " + ReadmePath + " or a page under "
                                       + DocumentationFolder + ".");
        }

        [Test]
        public void EveryRelativeLinkInTheReadmeAndThePagesOpensAFile() {
            var links = 0;
            var broken = new List<string>();

            foreach (var document in Documents()) {
                var folder = Path.GetDirectoryName(document) ?? string.Empty;

                foreach (var line in ProseLines(document)) {
                    foreach (Match match in Link.Matches(line)) {
                        var target = match.Groups[1].Value;

                        if (!IsRelative(target)) {
                            continue;
                        }

                        links++;
                        var anchor = target.IndexOf('#');
                        var path = Path.Combine(folder, anchor < 0 ? target : target.Substring(0, anchor));

                        if (!File.Exists(path)) {
                            broken.Add(document + " links to " + target + ", which is not a file.");
                        }
                    }
                }
            }

            Assert.Greater(links, 0, ReadmePath + " and the pages under " + DocumentationFolder
                                     + " hold no relative link.");
            Assert.IsEmpty(broken, broken.Count + " of the " + links + " relative links open no file:\n"
                                   + string.Join("\n", broken));
        }
    }
}
