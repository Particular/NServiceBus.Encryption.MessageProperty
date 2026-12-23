namespace NServiceBus.Encryption.MessageProperty
{
    using System;
    using System.Reflection;
    using System.Threading.Tasks;
    using Pipeline;

    class DecryptBehavior : IBehavior<IIncomingLogicalMessageContext, IIncomingLogicalMessageContext>
    {
        public DecryptBehavior(EncryptionInspector messageInspector, IEncryptionService encryptionService)
        {
            this.messageInspector = messageInspector;
            this.encryptionService = encryptionService;
        }

        public Task Invoke(IIncomingLogicalMessageContext context, Func<IIncomingLogicalMessageContext, Task> next)
        {
            var current = context.Message.Instance;

            foreach (var (target, member) in messageInspector.ScanObject(current))
            {
                DecryptMember(target, member, context);
            }

            context.UpdateMessageInstance(current, context.Message.MessageType);

            return next(context);
        }


        void DecryptMember(object target, MemberInfo property, IIncomingLogicalMessageContext context)
        {
            var encryptedValue = property.GetValue(target);

            if (encryptedValue is EncryptedString wireEncryptedString)
            {
                encryptionService.DecryptValue(wireEncryptedString, context);
            }

            if (encryptedValue is string stringToDecrypt)
            {
                encryptionService.DecryptValue(ref stringToDecrypt, context);
                property.SetValue(target, stringToDecrypt);
            }
        }

        IEncryptionService encryptionService;
        EncryptionInspector messageInspector;

        public class DecryptRegistration : RegisterStep
        {
            public DecryptRegistration(EncryptionInspector inspector, IEncryptionService encryptionService)
                : base("MessagePropertyDecryption", typeof(DecryptBehavior), "Invokes the decryption logic", b => new DecryptBehavior(inspector, encryptionService))
            {
                InsertBefore("MutateIncomingMessages");
            }
        }
    }
}
