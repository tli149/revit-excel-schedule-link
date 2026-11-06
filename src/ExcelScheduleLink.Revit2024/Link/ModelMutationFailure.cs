using System;
using Autodesk.Revit.DB;
using ExcelScheduleLink.Contracts;

namespace ExcelScheduleLink.Revit2024.Link
{
    internal sealed class ModelMutationFailure
    {
        public string Message { get; private set; }
        public bool FatalRegeneration { get; private set; }
        public bool TransactionStarted { get; private set; }
        public bool RollbackVerified { get; private set; }
        public ScheduleIntegrityFlowDecisions.ReloadFailureTransactionObservation
            Observation { get; private set; }

        internal static ModelMutationFailure Describe<T>(
            ModelMutationResult<T> result,
            ModelMutationOperation operation,
            string scheduleName = null,
            string failedAt = null)
        {
            if (result == null)
            {
                throw new ArgumentNullException("result");
            }
            if (result.Status == ModelMutationStatus.Committed)
            {
                throw new ArgumentException(
                    "A committed mutation cannot be described as a failure.", "result");
            }

            bool transactionStarted = result.TransactionStarted;
            bool rollbackVerified = transactionStarted && result.RollbackVerified;
            ScheduleIntegrityFlowDecisions.ReloadFailureTransactionObservation observation =
                result.Status == ModelMutationStatus.NotStarted
                    ? ObserveReloadFailure(false, result.StartStatus)
                    : ObserveReloadFailure(result.TransactionStarted, result.RollbackStatus);

            string message;
            bool fatalRegeneration = result.Status == ModelMutationStatus.FatalRegeneration;
            if (fatalRegeneration)
            {
                message = UserMessages.RegenerationFailure;
            }
            else if (result.Status == ModelMutationStatus.NotStarted)
            {
                string status = result.StartStatus.HasValue
                    ? result.StartStatus.Value.ToString() : string.Empty;
                if (ScheduleIntegrityFlowDecisions.MayQueryOwnershipAfterReloadFailure(
                    observation))
                {
                    message = UserMessages.MutationStartWithoutModelChanges(
                        operation, status, null);
                }
                else
                {
                    message = UserMessages.MutationStartWithRollback(
                        operation, status, rollbackVerified, null);
                }
            }
            else if (result.Status == ModelMutationStatus.StartThrew)
            {
                string cause = result.Exception == null
                    ? string.Empty : result.Exception.Message;
                if (ScheduleIntegrityFlowDecisions.MayQueryOwnershipAfterReloadFailure(
                    observation))
                {
                    message = UserMessages.MutationStartWithoutModelChanges(
                        operation, string.Empty, cause);
                }
                else
                {
                    message = UserMessages.MutationStartWithRollback(
                        operation, string.Empty, rollbackVerified, cause);
                }
            }
            else if (result.Status == ModelMutationStatus.Aborted)
            {
                message = UserMessages.MutationRolledBackFailure(
                    operation, result.AbortReason, rollbackVerified, failedAt);
            }
            else if (result.Status == ModelMutationStatus.CommitNotCommitted)
            {
                string status = result.CommitStatus.HasValue
                    ? result.CommitStatus.Value.ToString() : string.Empty;
                message = UserMessages.MutationCommitNotCompleted(
                    operation, status, rollbackVerified, failedAt);
            }
            else if (result.Status == ModelMutationStatus.Failed
                && result.Exception is UnsafeScheduleStyleException)
            {
                message = UserMessages.MutationUnsafeStyles(
                    operation, scheduleName, rollbackVerified);
            }
            else
            {
                string cause = result.Exception == null
                    ? string.Empty : result.Exception.Message;
                message = UserMessages.MutationRolledBackFailure(
                    operation, cause, rollbackVerified, failedAt);
            }

            return new ModelMutationFailure
            {
                Message = message ?? string.Empty,
                FatalRegeneration = fatalRegeneration,
                TransactionStarted = transactionStarted,
                RollbackVerified = rollbackVerified,
                Observation = observation
            };
        }

        private static ScheduleIntegrityFlowDecisions.ReloadFailureTransactionObservation
            ObserveReloadFailure(bool transactionStarted, TransactionStatus? status)
        {
            if (!status.HasValue)
            {
                return ScheduleIntegrityFlowDecisions
                    .ReloadFailureTransactionObservation.Unreadable;
            }
            switch (status.Value)
            {
                case TransactionStatus.Pending:
                    return ScheduleIntegrityFlowDecisions
                        .ReloadFailureTransactionObservation.Pending;
                case TransactionStatus.Committed:
                    return ScheduleIntegrityFlowDecisions
                        .ReloadFailureTransactionObservation.Committed;
                case TransactionStatus.RolledBack:
                    return ScheduleIntegrityFlowDecisions
                        .ReloadFailureTransactionObservation.RolledBack;
                case TransactionStatus.Uninitialized:
                    return transactionStarted
                        ? ScheduleIntegrityFlowDecisions
                            .ReloadFailureTransactionObservation.Unreadable
                        : ScheduleIntegrityFlowDecisions
                            .ReloadFailureTransactionObservation.NotStarted;
                default:
                    return ScheduleIntegrityFlowDecisions
                        .ReloadFailureTransactionObservation.Unreadable;
            }
        }
    }
}
