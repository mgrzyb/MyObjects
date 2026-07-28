using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MyObjects.Demo.Model.Products;

namespace MyObjects.Demo.Model.Orders
{
    public partial class SalesOrder : AggregateRoot
    {
        public virtual string Number { get; }
        public virtual OrderStatus Status { get; protected set; } = OrderStatus.New;
        
        private readonly ILazyLoadedCollection<SalesOrderLine> lines = new LazyLoadedCollection<SalesOrderLine>();
        public virtual ILazyLoadedEnumerable<SalesOrderLine> Lines => this.lines;

        public virtual Task<decimal> GetTotal() => this.Lines.Initialized(ls => ls.Sum(l => l.Value));

        public SalesOrder(string number)
        {
            this.Number = number;
        }

        protected internal virtual async Task<SalesOrderLine> AddLine(Product product, decimal price,
            decimal quantity = 1)
        {
            var line = new SalesOrderLine(this, product)
            {
                Price = price,
                Quantity = quantity
            };
            
            await this.lines.Add(line);
            
            return line;
        }

        protected internal virtual void Cancel()
        {
            this.Status = OrderStatus.Canceled;
            this.Publish(new SalesOrderCanceled(this));
        }

        protected internal virtual async Task RemoveLine(SalesOrderLine lineA)
        {
            await this.lines.Remove(lineA);
        }

        protected internal virtual async Task ClearLines()
        {
            await this.lines.Clear();
        }
    }
}