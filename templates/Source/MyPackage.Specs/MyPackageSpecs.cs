using FluentAssertions;
using Xunit;

namespace MyPackage.Specs;

public class MyPackageSpecs
{
    // To group tests related to a certain API or capability and avoid having to use long test names
    public class Capability
    {
        // Use a fact-based name
        [Fact]
        public void If_something_happens_it_does_something()
        {
            // Arrange

            // Act

            // Assert
            1.Should().Be(1);
        }
    }

{{~ if !source_only ~}}
    public class Greet
    {
        [Fact]
        public void Includes_the_given_name_in_the_greeting()
        {
            // Arrange
            var subject = new MyClass();

            // Act
            string greeting = subject.Greet("World");

            // Assert
            greeting.Should().Be("Hello, World!");
        }
    }
{{~ end ~}}
}
