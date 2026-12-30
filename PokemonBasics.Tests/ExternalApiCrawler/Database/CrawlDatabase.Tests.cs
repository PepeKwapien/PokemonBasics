using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using Moq.Protected;
using PokemonBasics.DataAccess;
using PokemonBasics.ExternalApiCrawler.Database;

namespace PokemonBasics.Tests.ExternalApiCrawler.Database
{
    // The commands that would be sent to Postgres. That it rolls back and doesn't block the API needs a real one
    [TestClass]
    public class CrawlDatabaseTests
    {
        private readonly List<string> _commands = new();
        private readonly Mock<DbTransaction> _transaction = new();
        private PokemonDatabaseContext _context = null!;
        private CrawlDatabase _database = null!;

        [TestInitialize]
        public void Initialize()
        {
            _context = new PokemonDatabaseContext(new DbContextOptionsBuilder<PokemonDatabaseContext>()
                .UseNpgsql("Host=none")
                .AddInterceptors(new NoConnection(), new NoTransaction(_transaction.Object), new NoCommands(_commands))
                .Options);
            _transaction.Protected().Setup<DbConnection>("DbConnection").Returns(_context.Database.GetDbConnection());
            _database = new CrawlDatabase(_context);
        }

        [TestCleanup]
        public void Cleanup()
        {
            _context.Dispose();
        }

        [TestMethod]
        public void BeginReplacement_EmptiesEveryTableInAnOrderTheForeignKeysAllow()
        {
            // Act
            _database.BeginReplacement();

            // Assert
            HashSet<string> emptied = new();

            foreach (string command in _commands)
            {
                System.Text.RegularExpressions.Match delete = Regex.Match(command, "^DELETE FROM \"(\\w+)\"");
                Assert.IsTrue(delete.Success, command);
                Empty(delete.Groups[1].Value, emptied);
            }

            string[] tables = _context.Model.GetEntityTypes().Select(type => type.GetTableName()!).Distinct().ToArray();
            CollectionAssert.AreEquivalent(tables, emptied.ToArray());
        }

        [TestMethod]
        public void Rollback_EndsTheTransactionWithoutACommit()
        {
            // Arrange
            _database.BeginReplacement();

            // Act
            _database.Rollback();

            // Assert
            _transaction.Verify(transaction => transaction.Commit(), Times.Never);
            _transaction.Protected().Verify("Dispose", Times.AtLeastOnce(), true, true);
            Assert.IsNull(_context.Database.CurrentTransaction);
        }

        [TestMethod]
        public void Commit_CommitsTheTransaction()
        {
            // Arrange
            _database.BeginReplacement();

            // Act
            _database.Commit();

            // Assert
            _transaction.Verify(transaction => transaction.Commit(), Times.Once);
            Assert.IsNull(_context.Database.CurrentTransaction);
        }

        // Does what Postgres does: a cascade empties the dependent table too, any other key needs it to be empty already
        private void Empty(string table, HashSet<string> emptied)
        {
            emptied.Add(table);

            foreach (IForeignKey key in _context.Model.GetEntityTypes().Where(type => type.GetTableName() == table).SelectMany(type => type.GetReferencingForeignKeys()))
            {
                string dependent = key.DeclaringEntityType.GetTableName()!;

                if (dependent == table || emptied.Contains(dependent))
                {
                    continue;
                }

                Assert.AreEqual(DeleteBehavior.Cascade, key.DeleteBehavior, $"{dependent} still refers to {table}");
                Empty(dependent, emptied);
            }
        }

        private class NoConnection : DbConnectionInterceptor
        {
            public override InterceptionResult ConnectionOpening(DbConnection connection, ConnectionEventData eventData, InterceptionResult result)
            {
                return InterceptionResult.Suppress();
            }
        }

        private class NoTransaction : DbTransactionInterceptor
        {
            private readonly DbTransaction _transaction;

            public NoTransaction(DbTransaction transaction)
            {
                _transaction = transaction;
            }

            public override InterceptionResult<DbTransaction> TransactionStarting(DbConnection connection, TransactionStartingEventData eventData, InterceptionResult<DbTransaction> result)
            {
                return InterceptionResult<DbTransaction>.SuppressWithResult(_transaction);
            }
        }

        private class NoCommands : DbCommandInterceptor
        {
            private readonly List<string> _commands;

            public NoCommands(List<string> commands)
            {
                _commands = commands;
            }

            // An Npgsql command doesn't accept the mocked transaction
            public override InterceptionResult<DbCommand> CommandCreating(CommandCorrelatedEventData eventData, InterceptionResult<DbCommand> result)
            {
                Mock<DbCommand> command = new();
                command.SetupAllProperties();
                command.Protected().Setup<DbParameterCollection>("DbParameterCollection").Returns(new Mock<DbParameterCollection>().Object);

                return InterceptionResult<DbCommand>.SuppressWithResult(command.Object);
            }

            public override InterceptionResult<int> NonQueryExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<int> result)
            {
                _commands.Add(command.CommandText);
                return InterceptionResult<int>.SuppressWithResult(0);
            }
        }
    }
}
