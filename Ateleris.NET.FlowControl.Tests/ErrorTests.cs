using System.Collections.Immutable;

namespace Ateleris.NET.FlowControl.Tests;

[TestFixture]
public class ErrorTests
{
    [Test]
    public void Defaults_AreEmptyMessageAndNoChildren()
    {
        var error = new TestError();

        Assert.Multiple(() =>
        {
            Assert.That(error.Message, Is.Empty);
            Assert.That(error.ChildErrors, Is.Null);
            Assert.That(error.IsComposite, Is.False);
        });
    }

    [Test]
    public void IsComposite_IsFalse_WhenChildErrorsIsEmpty()
    {
        var error = new TestError { ChildErrors = [] };

        Assert.That(error.IsComposite, Is.False);
    }

    [Test]
    public void IsComposite_IsTrue_WhenChildErrorsHasEntries()
    {
        var error = new TestError { ChildErrors = [new NotFoundError()] };

        Assert.That(error.IsComposite, Is.True);
    }

    [Test]
    public void ToString_WithoutMessage_ContainsOnlyCode()
    {
        Assert.That(new NotFoundError().ToString(), Is.EqualTo("Error[NotFoundError]"));
    }

    [TestCase(" ")]
    [TestCase("\t\n")]
    public void ToString_WithWhitespaceMessage_ContainsOnlyCode(string message)
    {
        Assert.That(
            new NotFoundError { Message = message }.ToString(), 
            Is.EqualTo("Error[NotFoundError]"));
    }

    [Test]
    public void ToString_WithMessage_ContainsCodeAndMessage()
    {
        var error = new NotFoundError { Message = "User 42 not found" };

        Assert.That(error.ToString(), Is.EqualTo("Error[NotFoundError]: User 42 not found"));
    }

    [Test]
    public void ToString_WithEmptyChildList_IsFormattedAsSimpleError()
    {
        var error = new ValidationError { Message = "Invalid", ChildErrors = [] };

        Assert.That(error.ToString(), Is.EqualTo("Error[ValidationError]: Invalid"));
    }

    [Test]
    public void ToString_Composite_ListsNumberedChildErrors()
    {
        var error = new ValidationError
        {
            Message = "Request is invalid",
            ChildErrors =
            [
                new TestError { Message = "Name is required" },
                new NotFoundError(),
            ],
        };

        const string expected =
            "CompositeError[ValidationError]: Request is invalid\n" +
            "  1. Error[TestError]: Name is required\n" +
            "  2. Error[NotFoundError]";

        Assert.That(error.ToString(), Is.EqualTo(expected));
    }
}
